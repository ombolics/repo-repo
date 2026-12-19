using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RepoDevTools.Features;

/// <summary>
/// LOCAL TESTING ONLY. Keeps the game's developer flag <c>PlatformManager.developerFlags.debug_console</c> on, which opens
/// the debug console (default key: backquote) and registers the developer-only chat commands. Normally the flag comes from
/// the developers' Unity Remote Config, which can overwrite it after startup, so it is checked again every second instead of
/// being set once. Uses reflection on purpose: these internals change between game versions (they are newer than the
/// GameLibs we compile against), and a missing member must switch the feature off with one log line, not break anything.
/// </summary>
internal sealed class DebugConsoleUnlock : MonoBehaviour
{
    private const float CheckIntervalSeconds = 1f;

    private float _nextCheck;
    private bool _disabled;
    private bool _forcedOn;
    private Handles? _handles;
    private object? _registeredOn;

    private void Update()
    {
        if (_disabled || Time.unscaledTime < _nextCheck)
        {
            return;
        }

        _nextCheck = Time.unscaledTime + CheckIntervalSeconds;
        bool wanted = Plugin.Settings.Enabled.Value && Plugin.Settings.UnlockDebugConsole.Value;
        if (!wanted && !_forcedOn)
        {
            return;
        }

        try
        {
            _handles ??= Handles.Find();
            if (_handles == null)
            {
                _disabled = true;
                Plugin.Log.LogWarning("Debug console unlock: the game's developer flag (Platforms.PlatformManager.developerFlags." +
                                      "debug_console) was not found in this game version, the switch does nothing.");
                return;
            }

            if (wanted)
            {
                KeepOn(_handles);
            }
            else
            {
                SwitchBackOff(_handles);
            }
        }
        catch (Exception e)
        {
            _disabled = true;
            Plugin.Log.LogError($"Debug console unlock failed and is off for this session: {e}");
        }
    }

    private void KeepOn(Handles handles)
    {
        object? flags = handles.Flags();
        if (flags == null)
        {
            return; // PlatformManager does not exist yet
        }

        bool wasOff = !handles.IsConsoleOn(flags);
        if (wasOff)
        {
            handles.SetConsole(flags, true);
            if (!_forcedOn)
            {
                _forcedOn = true;
                Plugin.Log.LogWarning("Debug console UNLOCKED for local testing: in a level press ` (backquote) and type help. " +
                                      "Do not use it in public lobbies; cash/upgrade/... change the current save.");
            }
        }

        // The game registers the developer-only commands when DebugCommandHandler starts with the flag on, or when Remote
        // Config changes the flag (switching it off unregisters them). Register them ourselves if neither happened.
        object? handler = handles.Handler();
        if (handler != null && (wasOff || !ReferenceEquals(handler, _registeredOn)) && handles.MissingDevCommands(handler))
        {
            handles.RegisterDevCommands(handler);
            _registeredOn = handler;
        }
    }

    private void SwitchBackOff(Handles handles)
    {
        object? flags = handles.Flags();
        if (flags != null)
        {
            handles.SetConsole(flags, false);
        }

        object? handler = handles.Handler();
        if (handler != null)
        {
            handles.RegisterDevCommands(handler); // with the flag off this unregisters the developer-only commands
        }

        _forcedOn = false;
        _registeredOn = null;
        Plugin.Log.LogInfo("Debug console locked again.");
    }

    /// <summary>Reflection handles to the game's developer switches, looked up once by name.</summary>
    private sealed class Handles
    {
        private const BindingFlags AnyStatic = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        private const BindingFlags AnyInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        private readonly FieldInfo _platformInstance;
        private readonly FieldInfo _developerFlags;
        private readonly FieldInfo _debugConsole;
        private readonly FieldInfo? _handlerInstance;
        private readonly FieldInfo? _devCommands;
        private readonly MethodInfo? _registerDevCommands;

        private Handles(
            FieldInfo platformInstance,
            FieldInfo developerFlags,
            FieldInfo debugConsole,
            FieldInfo? handlerInstance,
            FieldInfo? devCommands,
            MethodInfo? registerDevCommands)
        {
            _platformInstance = platformInstance;
            _developerFlags = developerFlags;
            _debugConsole = debugConsole;
            _handlerInstance = handlerInstance;
            _devCommands = devCommands;
            _registerDevCommands = registerDevCommands;
        }

        public static Handles? Find()
        {
            Assembly game = typeof(GameDirector).Assembly;
            Type? platformManager = game.GetType("Platforms.PlatformManager");
            FieldInfo? instance = platformManager?.GetField("instance", AnyStatic);
            FieldInfo? flags = platformManager?.GetField("developerFlags", AnyInstance);
            FieldInfo? debugConsole = flags?.FieldType.GetField("debug_console", AnyInstance);
            if (instance == null || flags == null || debugConsole == null || debugConsole.FieldType != typeof(bool))
            {
                return null;
            }

            Type? handler = game.GetType("DebugCommandHandler");
            return new Handles(
                instance,
                flags,
                debugConsole,
                handler?.GetField("instance", AnyStatic),
                handler?.GetField("_devCommands", AnyInstance),
                handler?.GetMethod("RegisterDevCommands", AnyInstance, null, Type.EmptyTypes, null));
        }

        /// <summary>The <c>developerFlags</c> object, or null while there is no PlatformManager.</summary>
        public object? Flags()
        {
            object? manager = _platformInstance.GetValue(null);
            return IsAlive(manager) ? _developerFlags.GetValue(manager) : null;
        }

        public bool IsConsoleOn(object flags) => _debugConsole.GetValue(flags) is bool on && on;

        public void SetConsole(object flags, bool on) => _debugConsole.SetValue(flags, on);

        public object? Handler()
        {
            object? handler = _handlerInstance?.GetValue(null);
            return IsAlive(handler) ? handler : null;
        }

        /// <summary>True when no developer-only command is registered (or when that cannot be told).</summary>
        public bool MissingDevCommands(object handler) =>
            !(_devCommands?.GetValue(handler) is IEnumerable names) || !names.GetEnumerator().MoveNext();

        public void RegisterDevCommands(object handler) => _registerDevCommands?.Invoke(handler, null);

        private static bool IsAlive(object? target) => target is Object unityObject ? unityObject != null : target != null;
    }
}
