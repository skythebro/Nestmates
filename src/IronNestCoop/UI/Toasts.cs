using System.Collections.Generic;
using IronNestCoop.Core;
using IronNestCoop.Sync;
using UnityEngine;

namespace IronNestCoop.UI
{
    /// <summary>
    /// Short messages in the top-left corner, under the crew list ("<name> joined", "<name> left"), each in the player's
    /// colour; they fade out after a few seconds. At most four at a time.
    /// </summary>
    public static class Toasts
    {
        const float Life = 5f, Fade = 1f;
        const int Max = 4;
        sealed class Toast { public string Text; public Color Color; public float At; }
        static readonly List<Toast> _list = new();

        /// <summary>For tests: the messages shown lately (newest last).</summary>
        public static readonly List<string> Recent = new();

        private static string _inProgressChatMessage = "";
        private static bool _messageJustSent = false;
        public static bool ChatOpen { get; private set; }

        public static void Add(string text, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;
            _list.Add(new Toast { Text = text, Color = color, At = Time.unscaledTime });
            while (_list.Count > Max) _list.RemoveAt(0);
            Recent.Add(text); if (Recent.Count > 20) Recent.RemoveAt(0);
            CoopLog.Info("[toast] " + text);
        }

        /// <summary>Draws from <paramref name="y"/> down; returns where the next thing may go.</summary>
        public static float Draw(float x, float y)
        {
            float now = Time.unscaledTime;
            _list.RemoveAll(t => now - t.At > Life);
            var keep = GUI.color;
            foreach (var t in _list)
            {
                float age = now - t.At;
                float a = age > Life - Fade ? Mathf.Clamp01((Life - age) / Fade) : Mathf.Clamp01(age / 0.2f);
                var size = Theme.Small.CalcSize(new GUIContent(t.Text));
                var r = new Rect(x, y, size.x + 30, 22);
                GUI.color = new Color(1, 1, 1, a);
                GUI.Box(r, GUIContent.none, Theme.Window);
                Theme.Dot(new Rect(r.x + 7, r.y + 2, 10, 18), new Color(t.Color.r, t.Color.g, t.Color.b, a), 8);
                GUI.Label(new Rect(r.x + 22, r.y + 2, size.x + 4, 18), t.Text, Theme.Small);
                y += 26;
            }
            GUI.color = keep;
            
            L.Begin(x, y, 250);
            string placeholder = "Enter Chat Message...";

            Rect chatRect;
            if (placeholder.Length > _inProgressChatMessage.Length)
                chatRect = new Rect(new Vector2(x, y), Theme.Field.CalcSize(new GUIContent(placeholder)));
            else
                chatRect= new Rect(new Vector2(x, y), Theme.Field.CalcSize(new GUIContent(_inProgressChatMessage)));
            
            _inProgressChatMessage = L.TextField(chatRect, "NestmatesChatBox", _inProgressChatMessage, 50, Theme.Field, "Enter Chat message...");
            ChatOpen = L.HasFocus("NestmatesChatBox");
            
            if (ChatOpen && (Event.current.type == EventType.KeyDown || Event.current.type == EventType.KeyUp))
            {
                Event.current.Use();
            }
            
            if (L.TakeSubmit("NestmatesChatBox"))
            {
                string msg = _inProgressChatMessage;
                _inProgressChatMessage = "";
                L.ClearFocus();
                if (Coop.InSession && !string.IsNullOrEmpty(msg))
                {
                    GameChat.Instance.SendMessage(msg);
                    Add($"You: {msg}", Theme.PlayerColor(PlayerInfo.Decode(Coop.Session.LocalPlayer.Info).Color));
                }

                _messageJustSent = true;
            }
            else if (!_messageJustSent)
            {
                if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return)
                {
                    L.SetFocus("NestmatesChatBox");
                    Event.current.Use();
                }
            }
            else if (Event.current.type == EventType.KeyUp)
            {
                _messageJustSent = false;
            }
            
            return y;
        }

        public static void Clear() => _list.Clear();
    }
}
