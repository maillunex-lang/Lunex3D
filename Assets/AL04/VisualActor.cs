using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Lunex.AL04
{
    public sealed class VisualActor : MonoBehaviour
    {
        public VisualProfile Profile { get; private set; }
        public Animator Animator { get; private set; }
        GameObject instance, effect;
        string state;
        AudioSource audioSource;
        AnimatorOverrideController overrides;

        public bool Equip(VisualProfile profile)
        {
            if (!profile || !profile.prefab) return false;
            StopAllCoroutines();
            if (effect) Destroy(effect);
            if (audioSource) audioSource.Stop();
            if (instance) { instance.SetActive(false); Destroy(instance); }
            if (overrides) Destroy(overrides);
            Profile = profile;
            instance = Instantiate(profile.prefab, transform, false);
            instance.transform.localScale *= profile.scale;
            Animator = instance.GetComponent<Animator>();
            state = null;
            if (Animator && profile.animator)
            {
                Animator.runtimeAnimatorController = profile.animator;
                var replacements = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                foreach (ClipView clip in profile.clips)
                    if (clip.controllerClip && clip.clip && clip.controllerClip != clip.clip)
                        replacements.Add(new KeyValuePair<AnimationClip, AnimationClip>(clip.controllerClip, clip.clip));
                if (replacements.Count != 0)
                {
                    overrides = new AnimatorOverrideController(profile.animator);
                    overrides.ApplyOverrides(replacements);
                    Animator.runtimeAnimatorController = overrides;
                }
            }
            foreach (WeaponView weapon in profile.weapons)
            {
                Transform socket = instance.transform.Find(weapon.socketPath);
                if (!socket) continue;
                Transform mounted = string.IsNullOrEmpty(weapon.mountedPath) ? null : instance.transform.Find(weapon.mountedPath);
                if (weapon.replacement)
                {
                    if (mounted) { mounted.gameObject.SetActive(false); Destroy(mounted.gameObject); }
                    mounted = Instantiate(weapon.replacement, socket, false).transform;
                    mounted.localPosition = Vector3.zero;
                    mounted.localRotation = Quaternion.identity;
                    mounted.localScale = Vector3.one;
                }
                else if (mounted && mounted.parent != socket) mounted.SetParent(socket, false);
            }
            return Animator;
        }

        public void Play(ClipView entry, bool restart)
        {
            if (!Animator || entry == null || (!restart && state == entry.state)) return;
            if (restart || state == null) Animator.Play(entry.state, 0, 0);
            else Animator.CrossFadeInFixedTime(entry.state, .12f, 0);
            state = entry.state;
        }

        public void PlayNamed(string label)
        {
            if (!Profile) return;
            ClipView entry = Array.Find(Profile.clips, item => item.label == label);
            Play(entry, false);
        }

        public void PreviewStateSound(AudioClip clip, float delay)
        {
            if (clip) StartCoroutine(PlayStateSound(clip, delay));
        }

        IEnumerator PlayStateSound(AudioClip clip, float delay)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            PlayAudio(new[] { clip });
        }

        public int PlayAudio(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0) return 0;
            if (!audioSource)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0;
            }
            int started = 0;
            foreach (AudioClip clip in clips)
                if (clip) { audioSource.PlayOneShot(clip); started++; }
            return started;
        }

        public void PreviewCast(SkillView skill, GameObject prefab, Transform target = null)
        {
            if (prefab) StartCoroutine(DelayedCast(skill, prefab, target));
        }

        IEnumerator DelayedCast(SkillView skill, GameObject prefab, Transform target)
        {
            Transform actorRoot = Animator ? Animator.transform : transform;
            Transform basis = skill.castAtTarget && target ? target : actorRoot;
            Vector3 position = basis.position;
            if (skill.castDelay > .0001f) yield return new WaitForSeconds(skill.castDelay);
            Transform anchor = skill.bindCast ? basis : null;
            if (anchor && !string.IsNullOrEmpty(skill.attachment))
                foreach (Transform node in anchor.GetComponentsInChildren<Transform>(true))
                    if (node.name == skill.attachment) { anchor = node; break; }
            Spawn(prefab, anchor, skill.castAtTarget ? position : actorRoot.position,
                skill.resetCastRotation, actorRoot.rotation, skill.castDuration > .001f ? skill.castDuration : skill.clip ? skill.clip.length : 0);
        }

        public void Show(GameObject prefab, string socketPath = "")
        {
            if (effect) Destroy(effect);
            if (!prefab) return;
            Transform anchor = Animator && !string.IsNullOrEmpty(socketPath) ? Animator.transform.Find(socketPath) : null;
            Spawn(prefab, anchor ? anchor : transform, transform.position, true, transform.rotation, 0, false);
        }

        void Spawn(GameObject prefab, Transform anchor, Vector3 position, bool reset, Quaternion rotation, float duration, bool normalize = true)
        {
            if (effect) Destroy(effect);
            effect = Instantiate(prefab, anchor, false);
            if (normalize)
            {
                effect.transform.localScale = Vector3.one;
                if (anchor) effect.transform.localPosition = Vector3.zero;
                else effect.transform.position = position;
                if (reset) effect.transform.localRotation = Quaternion.identity;
                else effect.transform.rotation = rotation;
            }
            float lifetime = 0;
            foreach (var particle in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = particle.main;
                lifetime = Mathf.Max(lifetime, main.startDelay.constantMax + main.duration + main.startLifetime.constantMax);
                if (particle.gameObject.activeInHierarchy) particle.Play(false);
            }
            Destroy(effect, duration > .001f ? duration : Mathf.Max(1, lifetime));
        }
    }
}
