using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace RealmRun
{
    /// <summary>Puts a skeleton the way a clip has it at some moment. The game says at what moment, so this has no clock of its own.</summary>
    sealed class ClipPlayer : IDisposable
    {
        static readonly Dictionary<string, Dictionary<string, AnimationClip>> files =
            new Dictionary<string, Dictionary<string, AnimationClip>>();

        readonly string file;
        readonly Dictionary<Clip, int> inputs = new Dictionary<Clip, int>();
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        int playing = -1;

        /// <summary>file: where in Resources the clips come from.</summary>
        public ClipPlayer(Animator animator, string file)
        {
            this.file = file;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Puppet");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, 0);
            AnimationPlayableOutput.Create(graph, "Body", animator).SetSourcePlayable(mixer);
            graph.Play();
        }

        public void Play(Clip clip, double at)
        {
            if (!inputs.TryGetValue(clip, out int n))
            {
                var made = AnimationClipPlayable.Create(graph, Takes(file)[clip.Take]);
                made.SetApplyFootIK(false);
                made.SetApplyPlayableIK(false);
                n = inputs[clip] = mixer.AddInput(made, 0);
            }
            if (playing != n)
            {
                if (playing >= 0)
                    mixer.SetInputWeight(playing, 0);
                mixer.SetInputWeight(n, 1);
                playing = n;
            }
            var p = mixer.GetInput(n);
            p.SetTime(at);
            p.SetTime(at);
            graph.Evaluate(0);
        }

        static Dictionary<string, AnimationClip> Takes(string file)
        {
            if (!files.TryGetValue(file, out var takes) || takes.Count == 0)
            {
                files[file] = takes = new Dictionary<string, AnimationClip>();
                foreach (var c in Resources.LoadAll<AnimationClip>(file))
                    takes[c.name] = c;
            }
            return takes;
        }

        public void Dispose()
        {
            if (graph.IsValid())
                graph.Destroy();
        }
    }
}
