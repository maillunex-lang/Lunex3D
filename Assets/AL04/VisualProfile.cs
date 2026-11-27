using System;
using UnityEngine;

namespace Lunex.AL04
{
    [Serializable] public sealed class ClipView
    {
        public string label, state, source;
        public AnimationClip clip, controllerClip;
    }

    [Serializable] public sealed class WeaponView
    {
        public string socketPath, source;
        public GameObject prefab;
        public string mountedPath;
        public GameObject replacement;
    }

    [Serializable] public sealed class SkillView
    {
        public int originalSkillId, actionId;
        public string skillId, attachment, audioKey;
        public AnimationClip clip;
        public bool bindCast, castAtTarget, resetCastRotation;
        [Min(0)] public float castDelay, castDuration;
        public GameObject[] castEffects, hurtEffects;
        public AudioClip[] audio;
        public AudioClip[] castAudio, impactAudio, voiceAudio;
    }

    public sealed class VisualProfile : ScriptableObject
    {
        public int classId;
        public string modelName;
        public GameObject bodySource, prefab;
        public RuntimeAnimatorController animator;
        public float scale = 1;
        public string rightHand, leftHand;
        public AudioClip receivedHitAudio, runtimeImpactAudio, deathAudio;
        public WeaponView[] weapons;
        public ClipView[] clips;
        public SkillView[] skills;
    }
}
