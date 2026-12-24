# Unbound Timeline (`com.unbound.timeline`)

Clean-room MIT-licensed replacement package for `com.unity.timeline` (`1.8.x`) built for the Unbound engine.

## Features
- Track-based Playables sequencing (`TimelineAsset`, `TrackAsset`, `TimelineClip`, `TimelinePlayable`).
- Built-in tracks: `AnimationTrack`, `ActivationTrack`, `AudioTrack`, `ControlTrack`, `GroupTrack`, `MarkerTrack`, `PlayableTrack`, `SignalTrack`.
- Signals, markers, and notifications (`Marker`, `SignalAsset`, `SignalEmitter`, `SignalReceiver`, `TimeNotificationBehaviour`).
- Control playables (`ActivationControlPlayable`, `DirectorControlPlayable`, `ParticleControlPlayable`, `PrefabControlPlayable`, `TimeControlPlayable`, `ITimeControl`).
- Zero-allocation steady-state evaluation hot paths and O(log N) / cursor-accelerated active-clip evaluation.
- Editor extensibility surface (`ClipEditor`, `TrackEditor`, `MarkerEditor`, `CustomTimelineEditorAttribute`, Actions, `TimelineEditor`, `TimelinePreferences`, `TimelineProjectSettings`, `UndoExtensions`).

## License
MIT License — Copyright (c) Unbound Contributors.
