# Voice chat and the local microphone

**Source and confidence.** Read from the IL of the installed game **0.5.0** (`Assembly-CSharp.dll`, `PhotonVoice.API.dll`),
2026-12-23, for the Caroler (ExoticEnemies). In our own words; nothing here was observed in a running game yet.

- `PlayerVoiceChat.instance` is the local player's voice object. It owns a Photon Voice `Recorder` and, once Photon has created
  the stream, a private `localVoice` (`LocalVoiceAudioShort` or `LocalVoiceAudioFloat`).
- The game taps its own microphone by adding a post-processor to that stream (`LocalVoiceFramed<T>.AddPostProcessor`), to measure
  loudness. A mod can add an `IProcessor<T>` the same way, and take it off with `RemoveProcessor`. `Process` is probably called on a
  Photon thread, so do not touch Unity objects there. Return the same buffer to leave the audio alone.
- `PushData` runs the processors only while `TransmitEnabled` is true: a muted player, or one not holding push-to-talk, yields no
  samples at all. Use the wall clock for timing, not the number of samples.
- `clipLoudness` (internal) is only a loudness value, too little for pitch.
- `SessionManager.micDeviceCurrent` (internal) is the microphone chosen in the settings: an empty string is the default
  device, `null` means that the player switched the microphone off.
- The settings menu's microphone test calls `Microphone.Start` itself and stops when the voice chat starts recording. Do not open
  a device that `Microphone.IsRecording` reports as busy.
