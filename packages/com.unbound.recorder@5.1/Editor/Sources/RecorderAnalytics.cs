// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;

namespace UnityEditor.Recorder
{
    internal static class RecorderAnalytics
    {
        [Serializable]
        internal struct AccumulationInfo
        {
            public bool enabled;
            public int num_samples;
            public string shutter_profile_range;
            public float shutter_begin;
            public float shutter_end;
            public bool subpixel_jitter;
            public float shutter_interval;
        }

        [Serializable]
        internal struct RecorderInfo
        {
            public string type;
            public string record_guid;
            public bool enabled;
        }

        [Serializable]
        internal struct AnimationRecorderInfo
        {
            public bool record_hierarchy;
            public bool clamped_tangets;
            public string anim_compression;
        }

        [Serializable]
        internal struct ImageRecorderInfo
        {
            public string source;
            public int output_resolution_w;
            public int output_resolution_h;
            public string media_format;
            public string color_space;
            public AccumulationInfo accumulation_info;
        }

        [Serializable]
        internal struct MovieRecorderInfo
        {
            public string source;
            public int output_resolution_w;
            public int output_resolution_h;
            public string media_format;
            public bool include_audio;
            public string codec_format;
            public string quality;
            public AccumulationInfo accumulation_info;
            public string encoder_type;
            public float target_bitrate;
            public uint keyframe_distance;
            public string encoding_profile;
            public uint b_frames;
        }

        [Serializable]
        internal struct AOVImageRecorderInfo
        {
            public int output_resolution_w;
            public int output_resolution_h;
            public string media_format;
            public string color_space;
            public string aov;
            public string media_compression_type;
            public int media_compression_level;
            public bool is_multi_part;
        }

        [Serializable]
        internal struct RecorderSessionStartEvent
        {
            public string recorder_session_guid;
            public bool exit_play_mode;
            public string recording_mode;
            public string playback_mode;
            public float target_fps;
            public bool cap_fps;
            public string triggered_by;
            public string render_pipeline;
            public List<RecorderInfo> recorder_info;
            public List<AnimationRecorderInfo> animation_recorder_info;
            public List<ImageRecorderInfo> image_recorder_info;
            public List<MovieRecorderInfo> movie_recorder_info;
            public List<AOVImageRecorderInfo> aov_recorder_info;
        }

        [Serializable]
        internal struct RecorderSessionEndEvent
        {
            public string recorder_session_guid;
            public string outcome;
            public int elapsed_ms;
            public int frames_recorded;
        }

        internal static RecorderSessionStartEvent LastStartEvent { get; private set; }
        internal static RecorderSessionEndEvent LastEndEvent { get; private set; }

        public static void SendStartEvent(string sessionGuid, RecorderControllerSettings settings, List<RecordingSession> sessions)
        {
            var evt = new RecorderSessionStartEvent
            {
                recorder_session_guid = sessionGuid ?? string.Empty,
                exit_play_mode = settings != null && settings.ExitPlayMode,
                recording_mode = settings != null ? settings.RecordMode.ToString() : string.Empty,
                playback_mode = settings != null ? settings.FrameRatePlayback.ToString() : string.Empty,
                target_fps = settings != null ? settings.FrameRate : 0.0f,
                cap_fps = settings != null && settings.CapFrameRate,
                triggered_by = "RecorderController",
                render_pipeline = HdrpHelper.GetActiveRenderPipelineName(),
                recorder_info = new List<RecorderInfo>(),
                animation_recorder_info = new List<AnimationRecorderInfo>(),
                image_recorder_info = new List<ImageRecorderInfo>(),
                movie_recorder_info = new List<MovieRecorderInfo>(),
                aov_recorder_info = new List<AOVImageRecorderInfo>()
            };

            if (sessions != null)
            {
                for (int i = 0; i < sessions.Count; i++)
                {
                    var s = sessions[i]?.settings;
                    if (s == null)
                        continue;

                    evt.recorder_info.Add(new RecorderInfo
                    {
                        type = s.GetType().Name,
                        record_guid = Guid.NewGuid().ToString("N"),
                        enabled = s.Enabled
                    });
                }
            }

            LastStartEvent = evt;
        }

        public static void SendEndEvent(string sessionGuid, string outcome, int elapsedMs, int framesRecorded)
        {
            LastEndEvent = new RecorderSessionEndEvent
            {
                recorder_session_guid = sessionGuid ?? string.Empty,
                outcome = outcome ?? string.Empty,
                elapsed_ms = elapsedMs,
                frames_recorded = framesRecorded
            };
        }
    }
}
