using Mono.Cecil.Cil;
using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

using Utils;


internal sealed class StageNavigationBar
{
    private Button back;
    private Button previous;
    private Button next;
    private Label stageName;

    private List<IDisposable> disposables = new();

    internal StageNavigationBar(UIDocument document)
    {
        findUIElements(document);
    }

    private void findUIElements(UIDocument document)
    {
        back = UI.FindElement<Button>("Back", document);
        previous = UI.FindElement<Button>("Previous", document);
        next = UI.FindElement<Button>("Next", document);
        stageName = UI.FindElement<Label>("StageName", document);
    }
    
    internal void RegisterEvents(Action<int> move)
    {
        disposables.Add(new UI.ButtonBinding<Scene.SceneData>(back, Scene.Load, new Scene.SceneData("MainMenu")));
        disposables.Add(new UI.ButtonBinding<int>(previous, move, -1));
        disposables.Add(new UI.ButtonBinding<int>(next, move, 1));
    }

    internal void Show(StageSelection selection)
    {
        previous.SetEnabled(selection.HasPrevious());
        next.SetEnabled(selection.HasNext());
        stageName.text = $"Stage: {selection.GetIndex() + 1} / {selection.GetCount()}";
    }

    public void Dispose()
    {
        foreach(var d in disposables)
        {
            d.Dispose();
        }
        disposables.Clear(); 
    }
}
