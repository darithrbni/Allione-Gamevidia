#if UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;

public static class FullscreenPlayMode
{
    private static EditorWindow fullscreenWindow;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromRect(ref RECT lprc, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    [MenuItem("Tools/Toggle Fullscreen Game View _F11")]
    public static void ToggleFullscreen()
    {
        if (fullscreenWindow != null)
        {
            fullscreenWindow.Close();
            fullscreenWindow = null;
            return;
        }

        Type gameViewType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        if (gameViewType == null) return;

        Rect editorPos = EditorGUIUtility.GetMainWindowPosition();
        RECT winRect = new RECT
        {
            Left = Mathf.RoundToInt(editorPos.x),
            Top = Mathf.RoundToInt(editorPos.y),
            Right = Mathf.RoundToInt(editorPos.xMax),
            Bottom = Mathf.RoundToInt(editorPos.yMax)
        };

        IntPtr monitor = MonitorFromRect(ref winRect, 2);
        MONITORINFO info = new MONITORINFO();
        info.cbSize = Marshal.SizeOf(typeof(MONITORINFO));

        Rect targetRect;
        if (GetMonitorInfo(monitor, ref info))
        {
            targetRect = new Rect(
                info.rcMonitor.Left,
                info.rcMonitor.Top,
                info.rcMonitor.Right - info.rcMonitor.Left,
                info.rcMonitor.Bottom - info.rcMonitor.Top
            );
        }
        else
        {
            targetRect = new Rect(0, 0, Screen.currentResolution.width, Screen.currentResolution.height);
        }

        fullscreenWindow = ScriptableObject.CreateInstance(gameViewType) as EditorWindow;
        fullscreenWindow.ShowPopup();
        fullscreenWindow.position = targetRect;
        fullscreenWindow.Focus();
    }
}
#endif