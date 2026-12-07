using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utils
{
    public static partial class UI
    {
        public static T FindElement<T>(string name, UIDocument document)
            where T : VisualElement
        {
            VisualElement root = document.rootVisualElement;
            T element = root.Q<T>(name);
            Debug.IsVaild(element);
            
            return element;
        }
    }
}