// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Timeline
{
    [Serializable]
    internal class DirectorNamedColor : ScriptableObject
    {
        public Color colorPlayhead = Color.white;
        public Color colorSelection = Color.white;
        public Color colorEndmarker = Color.gray;
        public Color colorGroup = Color.gray;
        public Color colorGroupTrackBackground = Color.gray;
        public Color colorAnimation = Color.blue;
        public Color colorAnimationRecorded = Color.red;
        public Color colorAudio = Color.yellow;
        public Color colorAudioWaveform = Color.yellow;
        public Color colorActivation = Color.green;
        public Color colorDropTarget = Color.cyan;
        public Color colorClipFont = Color.white;
        public Color colorInvalidClipOverlay = Color.red;
        public Color colorTrackBackground = Color.gray;
        public Color colorTrackHeaderBackground = Color.gray;
        public Color colorTrackDarken = Color.black;
        public Color colorTrackBackgroundRecording = Color.red;
        public Color colorInfiniteTrackBackgroundRecording = Color.red;
        public Color colorTrackBackgroundSelected = Color.blue;
        public Color colorTrackFont = Color.white;
        public Color colorClipUnion = Color.gray;
        public Color colorTopOutline3 = Color.gray;
        public Color colorDurationLine = Color.blue;
        public Color colorRange = Color.gray;
        public Color colorSequenceBackground = Color.black;
        public Color colorTooltipBackground = Color.black;
        public Color colorInfiniteClipLine = Color.gray;
        public Color colorDefaultTrackDrawer = Color.gray;
        public Color colorDuration = Color.blue;
        public Color colorRecordingClipOutline = Color.red;
        public Color colorAnimEditorBinding = Color.blue;
        public Color colorTimelineBackground = Color.black;
        public Color colorLockTextBG = Color.gray;
        public Color colorInlineCurveVerticalLines = Color.gray;
        public Color colorInlineCurveOutOfRangeOverlay = Color.gray;
        public Color colorInlineCurvesBackground = Color.black;
        public Color markerDrawerBackgroundColor = Color.gray;
        public Color markerHeaderDrawerBackgroundColor = Color.gray;
        public Color colorControl = Color.green;
        public Color colorSubSequenceBackground = Color.gray;
        public Color colorTrackSubSequenceBackground = Color.gray;
        public Color colorTrackSubSequenceBackgroundSelected = Color.blue;
        public Color colorSubSequenceOverlay = Color.gray;
        public Color colorSubSequenceDurationLine = Color.blue;
        public Color clipBckg = Color.gray;
        public Color clipSelectedBckg = Color.blue;
        public Color clipBorderColor = Color.white;
        public Color clipEaseBckgColor = Color.gray;
        public Color clipBlendIn = Color.gray;
        public Color clipBlendInSelected = Color.blue;
        public Color clipBlendOut = Color.gray;
        public Color clipBlendOutSelected = Color.blue;
    }
}
