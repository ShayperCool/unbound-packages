// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Recorder
{
    public abstract class Recorder : ScriptableObject
    {
        protected List<RecorderInput> m_Inputs;

        public bool Recording { get; protected set; }

        protected internal int RecordedFramesCount { get; internal set; }

        internal RecorderSettings SettingsBase { get; set; }

        internal bool SignalInputsOfStage(ERecordingSessionStage stage, RecordingSession session)
        {
            if (m_Inputs == null)
                return true;

            for (int i = 0; i < m_Inputs.Count; i++)
            {
                var input = m_Inputs[i];
                if (input == null)
                    continue;

                switch (stage)
                {
                    case ERecordingSessionStage.SessionCreated:
                        input.SessionCreated(session);
                        break;
                    case ERecordingSessionStage.BeginRecording:
                        input.BeginRecording(session);
                        break;
                    case ERecordingSessionStage.NewFrameStarting:
                        input.NewFrameStarting(session);
                        break;
                    case ERecordingSessionStage.NewFrameReady:
                        input.NewFrameReady(session);
                        break;
                    case ERecordingSessionStage.FrameDone:
                        input.FrameDone(session);
                        break;
                    case ERecordingSessionStage.EndRecording:
                        input.EndRecording(session);
                        break;
                }
            }
            return true;
        }

        protected internal virtual void Reset()
        {
            Recording = false;
            RecordedFramesCount = 0;
        }

        protected internal virtual void SessionCreated(RecordingSession session)
        {
            RecordedFramesCount = 0;
            m_Inputs = new List<RecorderInput>();
            var settings = session != null ? session.settings : SettingsBase;
            if (settings != null && settings.InputsSettings != null)
            {
                foreach (var inputSetting in settings.InputsSettings)
                {
                    if (inputSetting == null || inputSetting.InputType == null)
                        continue;

                    if (Activator.CreateInstance(inputSetting.InputType) is RecorderInput input)
                    {
                        input.settings = inputSetting;
                        m_Inputs.Add(input);
                    }
                }
            }

            SignalInputsOfStage(ERecordingSessionStage.SessionCreated, session);
        }

        protected internal virtual bool BeginRecording(RecordingSession session)
        {
            if (Recording)
                return false;

            if (session != null && session.settings != null)
                session.settings.FileNameGenerator.CreateDirectory(session);

            Recording = true;
            RecordedFramesCount = 0;
            SignalInputsOfStage(ERecordingSessionStage.BeginRecording, session);
            return true;
        }

        protected internal virtual void PrepareNewFrame(RecordingSession ctx)
        {
            SignalInputsOfStage(ERecordingSessionStage.NewFrameStarting, ctx);
        }

        protected internal virtual bool SkipFrame(RecordingSession ctx)
        {
            if (!Recording || ctx == null || ctx.settings == null)
                return true;

            var s = ctx.settings;
            int step = s.captureEveryNthFrame > 0 ? s.captureEveryNthFrame : 1;
            if (ctx.SessionFrameCount % step != 0)
                return true;

            switch (s.RecordMode)
            {
                case RecordMode.SingleFrame:
                    return ctx.SessionFrameCount != s.StartFrame;
                case RecordMode.FrameInterval:
                    return ctx.SessionFrameCount < s.StartFrame || ctx.SessionFrameCount > s.EndFrame;
                case RecordMode.TimeInterval:
                    return ctx.ElapsedSessionTime < s.StartTime || ctx.ElapsedSessionTime > s.EndTime;
                case RecordMode.Manual:
                default:
                    return false;
            }
        }

        protected internal virtual bool SkipSubFrame(RecordingSession ctx)
        {
            return false;
        }

        protected internal abstract void RecordFrame(RecordingSession ctx);

        protected internal virtual void EndRecording(RecordingSession session)
        {
            if (!Recording)
                return;

            Recording = false;
            SignalInputsOfStage(ERecordingSessionStage.EndRecording, session);

            if (session != null && session.settings != null)
                session.settings.Take++;
        }

        internal bool HasRenderTextureInput()
        {
            if (m_Inputs == null)
                return false;
            for (int i = 0; i < m_Inputs.Count; i++)
            {
                if (m_Inputs[i] is BaseRenderTextureInput)
                    return true;
            }
            return false;
        }

        internal void DisposeInputs()
        {
            if (m_Inputs == null)
                return;

            for (int i = 0; i < m_Inputs.Count; i++)
            {
                m_Inputs[i]?.Dispose();
            }
            m_Inputs.Clear();
        }

        protected internal void ConsoleLogMessage(string message, LogType logType)
        {
            if (string.IsNullOrEmpty(message))
                return;

            switch (logType)
            {
                case LogType.Error:
                case LogType.Exception:
                case LogType.Assert:
                    Debug.LogError(message);
                    break;
                case LogType.Warning:
                    Debug.LogWarning(message);
                    break;
                default:
                    if (RecorderOptions.VerboseMode)
                        Debug.Log(message);
                    break;
            }
        }
    }

    internal enum ERecordingSessionStage
    {
        SessionCreated,
        BeginRecording,
        NewFrameStarting,
        NewFrameReady,
        FrameDone,
        EndRecording
    }
}
