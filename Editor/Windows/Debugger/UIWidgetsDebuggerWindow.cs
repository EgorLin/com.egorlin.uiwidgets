using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace EgorLin.UIWidgets.Editor
{
    public sealed class UIWidgetsDebuggerWindow : EditorWindow
    {
        private readonly List<WindowService> _services = new List<WindowService>();
        private ScrollView _content;

        [MenuItem("Tools/UIWidgets/Runtime Debugger")]
        public static void Open()
        {
            var wnd = GetWindow<UIWidgetsDebuggerWindow>();
            wnd.titleContent = new GUIContent("UIWidgets Runtime Debugger");
            wnd.minSize = new Vector2(520f, 360f);
        }

        private void CreateGUI()
        {
            var root = rootVisualElement;
            root.style.paddingLeft = 10;
            root.style.paddingRight = 10;
            root.style.paddingTop = 8;

            var header = new VisualElement
            {
                style =
                {
                    flexDirection = FlexDirection.Row,
                    justifyContent = Justify.SpaceBetween,
                    alignItems = Align.Center,
                    marginBottom = 8
                }
            };
            header.Add(new Label("Live WindowService Instances")
            {
                style = { fontSize = 15, unityFontStyleAndWeight = FontStyle.Bold }
            });
            header.Add(new Button(Refresh) { text = "Refresh Now" });
            root.Add(header);

            _content = new ScrollView { style = { flexGrow = 1 } };
            root.Add(_content);

            root.schedule.Execute(Refresh).Every(200);
            Refresh();
        }

        private void Refresh()
        {
            if (_content == null)
            {
                return;
            }

            _content.Clear();
            if (!Application.isPlaying)
            {
                _content.Add(new HelpBox("Enter PlayMode to inspect live WindowService instances.", HelpBoxMessageType.Info));
                return;
            }

            WindowServiceDiagnostics.GetActiveServices(_services);
            if (_services.Count == 0)
            {
                _content.Add(new HelpBox("No active WindowService instances registered.", HelpBoxMessageType.Info));
                return;
            }

            for (var s = 0; s < _services.Count; s++)
            {
                var service = _services[s];
                var box = new VisualElement
                {
                    style =
                    {
                        backgroundColor = new Color(0.16f, 0.17f, 0.2f, 0.65f),
                        paddingLeft = 8,
                        paddingRight = 8,
                        paddingTop = 6,
                        paddingBottom = 6,
                        marginBottom = 8
                    }
                };

                var serviceHeader = new VisualElement
                {
                    style = { flexDirection = FlexDirection.Row, justifyContent = Justify.SpaceBetween, marginBottom = 4 }
                };
                serviceHeader.Add(new Label($"WindowService #{s + 1} — Opened: {service.OpenedScreens.Count}")
                {
                    style = { unityFontStyleAndWeight = FontStyle.Bold }
                });
                serviceHeader.Add(new Button(() => service.HideAllAsync().Forget()) { text = "Hide All" });
                box.Add(serviceHeader);

                var opened = service.OpenedScreens;
                for (var i = 0; i < opened.Count; i++)
                {
                    var screen = opened[i];
                    if (screen == null)
                    {
                        continue;
                    }

                    var row = new VisualElement
                    {
                        style =
                        {
                            flexDirection = FlexDirection.Row,
                            justifyContent = Justify.SpaceBetween,
                            alignItems = Align.Center,
                            marginTop = 2,
                            marginBottom = 2
                        }
                    };

                    var order = screen.Canvas != null ? screen.Canvas.sortingOrder : 0;
                    var info = $"[L{screen.ActiveLayer} | Ord {order}] {screen.name} — {screen.State} | {screen.FocusState} | Rendered:{screen.IsRendered}";
                    row.Add(new Label(info));

                    var actions = new VisualElement { style = { flexDirection = FlexDirection.Row } };
                    var capturedScreen = screen;
                    actions.Add(new Button(() => Selection.activeObject = capturedScreen.gameObject) { text = "Select" });
                    actions.Add(new Button(() => service.HideAsync(capturedScreen).Forget()) { text = "Hide" });
                    actions.Add(new Button(() => service.HideAsync(capturedScreen, immediate: true).Forget()) { text = "Immediate" });
                    row.Add(actions);

                    box.Add(row);
                }

                _content.Add(box);
            }
        }
    }
}
