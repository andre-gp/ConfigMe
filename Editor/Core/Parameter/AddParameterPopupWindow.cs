// AddParameterPopup.cs
using ConfigMe;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;

namespace ConfigMe.EditorCM
{
    public class AddParameterPopupWindow : PopupWindowContent
    {
        List<Parameter> allParameters;
        HashSet<string> existingPaths;
        Action<Parameter> onSelect;

        public AddParameterPopupWindow(IEnumerable<Parameter> allParams, IEnumerable<string> existingPaths, Action<Parameter> onSelect)
        {
            this.allParameters = new List<Parameter>(allParams);
            this.existingPaths = new HashSet<string>(existingPaths ?? Array.Empty<string>());
            this.onSelect = onSelect;
        }

        // Called to build UIToolkit UI
        public override VisualElement CreateGUI()
        {
            // Use the provided rootVisualElement
            var root = new VisualElement();
            root.style.width = 320;
            root.style.height = 360;
            root.style.paddingLeft = 6;
            root.style.paddingRight = 6;
            root.style.paddingTop = 6;

            // Search field
            var search = new TextField();
            search.RegisterValueChangedCallback(evt => RebuildList(root, evt.newValue));
            root.Add(search);

            // Scroll area for rows
            var scroll = new ScrollView();
            scroll.name = "contentScroll";
            scroll.style.flexGrow = 1;
            scroll.contentContainer.style.flexDirection = FlexDirection.Column;
            root.Add(scroll);

            // Initial population
            RebuildList(root, "");

            return root;
        }

        void RebuildList(VisualElement root, string filter)
        {
            var scroll = root.Q<ScrollView>("contentScroll");
            if (scroll == null) return;
            scroll.Clear();

            var filtered = allParameters
                .Where(p => !existingPaths.Contains(AssetDatabase.GetAssetPath(p)))
                .Where(p => string.IsNullOrEmpty(filter) || p.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(p => p.name);

            foreach (var p in filtered)
            {
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.alignItems = Align.Center;
                row.style.height = 22;
                row.style.minHeight = 22;
                row.style.marginBottom = 2;
                row.style.paddingLeft = 4;
                row.style.paddingRight = 4;
                row.style.width = Length.Percent(100);
                //row.AddToClassList("list-row");

                // optional icon
                //var icon = GetIconForParameter(p);
                //if (icon != null)
                //{
                //    var img = new Image();
                //    img.image = icon;
                //    img.style.width = 18;
                //    img.style.height = 18;
                //    img.style.marginRight = 6;
                //    row.Add(img);
                //}

                // label (name)
                var label = new Label(p.name) { name = "label" };
                label.style.unityTextAlign = TextAnchor.MiddleLeft;
                label.style.unityFontStyleAndWeight = FontStyle.Normal;
                label.style.flexGrow = 1;
                row.Add(label);

                // small description (optional)
                var descText = GetShortDescription(p);
                if (!string.IsNullOrEmpty(descText))
                {
                    var desc = new Label(descText) { name = "desc" };
                    desc.style.fontSize = 10;
                    desc.style.opacity = 0.7f;
                    desc.style.marginLeft = 6;
                    desc.style.alignSelf = Align.Center;
                    row.Add(desc);
                }

                // store the parameter reference
                row.userData = p;

                row.AddManipulator(new ContextualMenuManipulator((ContextualMenuPopulateEvent callback) =>
                {
                    callback.menu.AppendAction("Add Parameter", (x) =>
                    {
                        Debug.Log("Add Parameter");
                    });

                    callback.menu.AppendAction("Select Asset", (x) =>
                    {
                        EditorGUIUtility.PingObject(p);
                        //Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                    });
                }));

                // hover visual feedback
                row.RegisterCallback<MouseEnterEvent>(evt =>
                {
                    row.style.backgroundColor = new StyleColor(new Color(0.18f, 0.18f, 0.18f, 1f));
                });
                row.RegisterCallback<MouseLeaveEvent>(evt =>
                {
                    row.style.backgroundColor = new StyleColor(Color.clear);
                });

                // click handler (left mouse)
                row.RegisterCallback<MouseDownEvent>(evt =>
                {
                    if (evt.button != 0) return;
                    var item = row.userData as Parameter;
                    if (item != null)
                    {
                        onSelect?.Invoke(item);
                        Debug.Log(item);
                        // close the popup so it behaves like Unity's add-component menu
                        // PopupWindow closes automatically on focus change, but explicit close is fine:
                        //editorWindow?.Close();
                    }
                    evt.StopPropagation();
                });

                // allow row to be focusable for keyboard in future
                row.focusable = true;

                // tooltip: show asset path for clarity
                row.tooltip = AssetDatabase.GetAssetPath(p);

                scroll.Add(row);
            }

            if (!filtered.Any())
            {
                var none = new Label("No parameters available.");
                none.style.unityTextAlign = TextAnchor.MiddleCenter;
                none.style.marginTop = 8;
                scroll.Add(none);
            }
        }

        // Helpers: try to get an icon field from your Parameter SO (optional)
        Texture2D GetIconForParameter(Parameter p)
        {
            var so = new SerializedObject(p);
            var iconProp = so.FindProperty("icon"); // adapt property name if different
            if (iconProp != null && iconProp.objectReferenceValue is Texture2D tex) return tex;
            return null;
        }

        string GetShortDescription(Parameter p)
        {
            var so = new SerializedObject(p);
            var d = so.FindProperty("description"); // adapt property name if different
            if (d != null) return d.stringValue?.Split('\n').FirstOrDefault() ?? "Testing";
            return "Testing";
        }
    }
}

