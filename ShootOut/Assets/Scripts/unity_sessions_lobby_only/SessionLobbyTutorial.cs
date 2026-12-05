using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;


public sealed class SessionLobbyTutorial : MonoBehaviour
{
    private const int MAX_PLAYERS = 10;

    private readonly List<ISessionInfo> rooms = new List<ISessionInfo>();
    private ISession currentSession;

    private string roomName = "Test Room";
    private string joinCode = "";
    private string status = "Initializing Unity Services...";
    private bool ready;
    private bool busy;
    private Vector2 scrollPosition;

    private async void Start()
    {
        busy = true;
        try
        {
            await UnityServices.InitializeAsync();

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }

            ready = true;
            status = "Signed in: " + AuthenticationService.Instance.PlayerId;
            await queryRoomsInternalAsync();
        }
        catch (Exception ex)
        {
            status = "Initialization failed: " + ex.Message;
            Debug.LogException(ex);
        }
        finally
        {
            busy = false;
        }
    }

    // All UI operations go through this method to prevent duplicate requests.
    private async void run(Func<Task> operation)
    {
        if (!ready || busy)
            return;

        busy = true;
        try
        {
            await operation();
        }
        catch (Exception ex)
        {
            status = "Request failed: " + ex.Message;
            Debug.LogException(ex);
        }
        finally
        {
            busy = false;
        }
    }

    private void createRoom()
    {
        if (currentSession != null)
            return;

        run(createSessionAsync);
    }

    private async Task createSessionAsync()
    {
        var options = new SessionOptions
        {
            Name = string.IsNullOrWhiteSpace(roomName) ? "Untitled Room" : roomName.Trim(),
            MaxPlayers = MAX_PLAYERS,
            IsPrivate = false,
            IsLocked = false
        };
        // No WithRelayNetwork(): this demo creates only a lobby session.
        var session = await MultiplayerService.Instance.CreateSessionAsync(options);
        setCurrentSession(session);
        status = "Room created. Invite code: " + session.Code;
    }

    private void refreshRooms()
    {
        run(queryRoomsInternalAsync);
    }

    private async Task queryRoomsInternalAsync()
    {
        var query = new QuerySessionsOptions { Count = 25 };
        var results = await MultiplayerService.Instance.QuerySessionsAsync(query);

        rooms.Clear();
        rooms.AddRange(results.Sessions);
        status = "Found " + rooms.Count + " joinable public room(s).";
    }

    private void joinById(string sessionId)
    {
        if (currentSession != null || string.IsNullOrWhiteSpace(sessionId))
            return;

        run(joinSessionByIdAsync);

        async Task joinSessionByIdAsync()
        {
            var session = await MultiplayerService.Instance.JoinSessionByIdAsync(sessionId);
            setCurrentSession(session);
            status = "Joined room: " + session.Name;
        }
    }

    private void joinByCode()
    {
        if (currentSession != null || string.IsNullOrWhiteSpace(joinCode))
            return;

        run(joinSessionByCodeAsync);
    }

    private async Task joinSessionByCodeAsync()
    {
        var session = await MultiplayerService.Instance.JoinSessionByCodeAsync(joinCode.Trim());
        setCurrentSession(session);
        status = "Joined by code: " + session.Name;
    }

    private void leaveRoom()
    {
        if (currentSession == null)
            return;

        run(leaveSessionAsync);
    }

    private async Task leaveSessionAsync()
    {
        ISession leaving = currentSession;
        await leaving.LeaveAsync();
        if (ReferenceEquals(currentSession, leaving))
            setCurrentSession(null);
        status = "Left the room.";
        await queryRoomsInternalAsync();
    }

    private void deleteRoom()
    {
        if (currentSession == null || !currentSession.IsHost)
            return;

        run(deleteSessionAsync);
    }

    private async Task deleteSessionAsync()
    {
        ISession deleting = currentSession;
        await deleting.AsHost().DeleteAsync();
        if (ReferenceEquals(currentSession, deleting))
            setCurrentSession(null);
        status = "Deleted the room.";
        await queryRoomsInternalAsync();
    }

    private void setCurrentSession(ISession session)
    {
        if (currentSession != null)
        {
            currentSession.Changed -= onSessionChanged;
            currentSession.Deleted -= onSessionDeleted;
        }

        currentSession = session;

        if (currentSession != null)
        {
            currentSession.Changed += onSessionChanged;
            currentSession.Deleted += onSessionDeleted;
        }
    }

    private void onSessionChanged()
    {
        // Session properties such as PlayerCount are updated by the SDK.
        // OnGUI displays currentSession's latest values on its next repaint.
    }

    private void onSessionDeleted()
    {
        setCurrentSession(null);
        status = "This room was deleted by the host.";
    }

    private void OnDestroy()
    {
        // Unsubscribe when the scene object is destroyed.
        // Use the Leave button for an explicit backend leave request.
        setCurrentSession(null);
    }

    // The built-in immediate-mode UI keeps this tutorial to one C# file.
    private void OnGUI()
    {
        float width = Mathf.Max(250f, Screen.width - 32f);
        float height = Mathf.Max(200f, Screen.height - 32f);
        GUILayout.BeginArea(new Rect(16f, 16f, width, height), GUI.skin.box);
        scrollPosition = GUILayout.BeginScrollView(scrollPosition);

        GUILayout.Label("UNITY SESSIONS - LOBBY ONLY");
        GUILayout.Label(status);
        if (busy)
            GUILayout.Label("Processing...");

        GUILayout.Space(12f);
        if (currentSession == null)
        {
            GUILayout.Label("Create room (up to 10 players)");
            roomName = GUILayout.TextField(roomName, 60);

            GUI.enabled = ready && !busy;
            if (GUILayout.Button("Create public room", GUILayout.Height(32f)))
                createRoom();

            GUILayout.Space(12f);
            GUILayout.Label("Join with invite code");
            joinCode = GUILayout.TextField(joinCode, 40);
            GUI.enabled = ready && !busy && !string.IsNullOrWhiteSpace(joinCode);
            if (GUILayout.Button("Join by code", GUILayout.Height(32f)))
                joinByCode();

            GUILayout.Space(12f);
            GUI.enabled = ready && !busy;
            if (GUILayout.Button("Refresh public rooms", GUILayout.Height(32f)))
                refreshRooms();

            GUI.enabled = true;
            GUILayout.Label("Available rooms: " + rooms.Count);
            foreach (var info in rooms)
            {
                GUILayout.BeginHorizontal(GUI.skin.box);
                GUILayout.Label(info.Name + " (" + "1" + "/" + info.MaxPlayers + ")", GUILayout.MinWidth(130f));
                GUI.enabled = ready && !busy;
                string roomId = info.Id;
                if (GUILayout.Button("Join", GUILayout.Width(85f)))
                    joinById(roomId);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
        }
        else
        {
            GUILayout.Label("CURRENT ROOM");
            GUILayout.Label("Name: " + currentSession.Name);
            GUILayout.Label("ID: " + currentSession.Id);
            GUILayout.Label("Code: " + currentSession.Code);
            GUILayout.Label("Players: " + currentSession.PlayerCount + "/" + currentSession.MaxPlayers);
            GUILayout.Label("Role: " + (currentSession.IsHost ? "Host" : "Member"));

            GUI.enabled = ready && !busy;
            if (GUILayout.Button("Leave room", GUILayout.Height(32f)))
                leaveRoom();

            GUI.enabled = ready && !busy && currentSession.IsHost;
            if (GUILayout.Button("Delete room (Host only)", GUILayout.Height(32f)))
                deleteRoom();
        }

        GUI.enabled = true;
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}
