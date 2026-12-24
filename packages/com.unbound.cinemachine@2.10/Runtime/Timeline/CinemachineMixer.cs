// MIT License - Copyright (c) 2026 Unbound Contributors
#if CINEMACHINE_TIMELINE
using Cinemachine;
using UnityEngine;
using UnityEngine.Playables;

internal sealed class CinemachineMixer : PlayableBehaviour
{
    public delegate float MasterDirectorDelegate();
    public static MasterDirectorDelegate GetMasterPlayableDirector;

    private ICameraOverrideStack mBrainOverrideStack;
    private int mBrainOverrideId = -1;

    public override void OnPlayableDestroy(Playable playable)
    {
        if (mBrainOverrideStack != null)
        {
            mBrainOverrideStack.ReleaseCameraOverride(mBrainOverrideId);
            mBrainOverrideId = -1;
        }
    }

    public override void PrepareFrame(Playable playable, FrameData info)
    {
    }

    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        base.ProcessFrame(playable, info, playerData);

        GameObject go = playerData as GameObject;
        if (go == null)
            mBrainOverrideStack = (ICameraOverrideStack)playerData;
        else
            mBrainOverrideStack = go.GetComponent<ICameraOverrideStack>();

        if (mBrainOverrideStack == null)
            return;

        int activeInputs = 0;
        int clipIndexA = -1;
        int clipIndexB = -1;
        bool incomingIsB = true;
        float weightB = 1f;

        for (int i = 0; i < playable.GetInputCount(); ++i)
        {
            float weight = playable.GetInputWeight(i);
            ScriptPlayable<CinemachineShotPlayable> clip = (ScriptPlayable<CinemachineShotPlayable>)playable.GetInput(i);
            CinemachineShotPlayable shot = clip.GetBehaviour();
            if (shot != null && shot.IsValid && playable.GetPlayState() == PlayState.Playing && weight > 0f)
            {
                clipIndexA = clipIndexB;
                clipIndexB = i;
                weightB = weight;
                if (++activeInputs == 2)
                {
                    if (clip.GetTime() >= clip.GetDuration() / 2.0)
                        incomingIsB = false;
                    else
                        incomingIsB = true;
                }
            }
        }

        if (activeInputs == 1 && weightB < 1f && playable.GetInput(clipIndexB).GetTime() > playable.GetInput(clipIndexB).GetDuration() / 2.0)
            incomingIsB = false;

        if (!incomingIsB)
        {
            int tmp = clipIndexA;
            clipIndexA = clipIndexB;
            clipIndexB = tmp;
            weightB = 1f - weightB;
        }

        ICinemachineCamera camA = null;
        if (clipIndexA >= 0)
            camA = ((ScriptPlayable<CinemachineShotPlayable>)playable.GetInput(clipIndexA)).GetBehaviour().VirtualCamera;

        ICinemachineCamera camB = null;
        if (clipIndexB >= 0)
            camB = ((ScriptPlayable<CinemachineShotPlayable>)playable.GetInput(clipIndexB)).GetBehaviour().VirtualCamera;

        float deltaTime = info.deltaTime;
        if (!Application.isPlaying)
        {
            if (mBrainOverrideId < 0)
                deltaTime = -1f;
        }

        mBrainOverrideId = mBrainOverrideStack.SetCameraOverride(mBrainOverrideId, camA, camB, weightB, deltaTime);
    }
}
#endif
