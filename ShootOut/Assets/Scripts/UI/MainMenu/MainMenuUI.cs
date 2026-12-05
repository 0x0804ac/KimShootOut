using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

using Utils;

[RequireComponent(typeof(UIDocument))]
public class MainMenuUI : MonoBehaviour
{
    private Button singlePlay;
    private Button multiPlay;
    private Button option;

    private List<IDisposable> disposables = new();

    private void OnEnable()
    {
        init();
        registerEvents();
    }

    private void OnDisable()
    {
        dispose();
    }

    private void init()
    {
        UIDocument document = GetComponent<UIDocument>();

        singlePlay = UI.FindElement<Button>("SinglePlay", document);
        multiPlay = UI.FindElement<Button>("MultiPlay", document);
        option = UI.FindElement<Button>("Option", document);
    }

    private void registerEvents()
    {
        disposables.Add(new UI.ButtonBinding<Scene.SceneData>(singlePlay, Scene.Load, new Scene.SceneData("SinglePlay")));
        disposables.Add(new UI.ButtonBinding<Scene.SceneData>(multiPlay, Scene.Load, new Scene.SceneData("MultiPlay")));
    }

    private void dispose()
    {
        foreach(var d in disposables)
        {
            d.Dispose();
        }

        disposables.Clear();
    }

}
