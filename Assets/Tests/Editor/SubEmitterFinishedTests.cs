using System.Collections.Generic;
using Coffee.UIExtensions;
using Coffee.UIParticleInternal;
using NUnit.Framework;
using UnityEngine;

namespace Coffee.UIParticle.Editor.Tests
{
    public class SubEmitterFinishedTests
    {
        private const float k_DeltaTime = 1f / 30;

        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        private static ParticleSystem CreateSystem(string name, Transform parent, float lifetime, short burst)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.1f;
            main.startLifetime = lifetime;
            main.startSpeed = 0;
            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0, burst) });
            go.SetActive(true);
            return ps;
        }

        private static void AddSubEmitter(ParticleSystem parent, ParticleSystem sub)
        {
            var subEmitters = parent.subEmitters;
            subEmitters.enabled = true;
            subEmitters.AddSubEmitter(sub, ParticleSystemSubEmitterType.Death,
                ParticleSystemSubEmitterProperties.InheritNothing);
        }

        // Steps the root the way UIParticleRenderer does in play mode: cleared and paused at the start, simulated
        // without children, and stopped once its duration is over.
        private static void Step(ParticleSystem root, int frames)
        {
            for (var i = 0; i < frames; i++)
            {
                root.Simulate(k_DeltaTime, false, false, false);
                if (root.main.duration <= root.time)
                {
                    root.Stop(false);
                }
            }
        }

        private (ParticleSystem root, ParticleSystem sub) CreateEffect()
        {
            _root = new GameObject("Effect");
            var root = CreateSystem("Root", _root.transform, 0.2f, 3);
            var sub = CreateSystem("Sub", root.transform, 0.5f, 2);
            AddSubEmitter(root, sub);
            root.Play();
            root.Clear();
            root.Pause();
            return (root, sub);
        }

        [Test]
        public void IsFinished_SubEmitterTree_FalseWhileSubEmitterParticlesLive()
        {
            var (root, sub) = CreateEffect();
            Step(root, 12); // 0.4s: the root particles died at 0.2s and the sub-emitter's live until 0.7s.

            Assert.That(root.particleCount, Is.Zero);
            Assert.That(sub.particleCount, Is.GreaterThan(0));
            Assert.That(UIParticleRenderer.IsFinished(root, root), Is.False);
            Assert.That(UIParticleRenderer.IsFinished(sub, root), Is.False);
        }

        [Test]
        public void IsFinished_SubEmitterTree_TrueAfterLastParticle()
        {
            var (root, sub) = CreateEffect();
            Step(root, 60);

            Assert.That(root.particleCount + sub.particleCount, Is.Zero);
            Assert.That(UIParticleRenderer.IsFinished(root, root), Is.True);
            Assert.That(UIParticleRenderer.IsFinished(sub, root), Is.True);
        }

        [Test]
        public void IsFinished_PausedBeforeStart_False()
        {
            var (root, sub) = CreateEffect();

            Assert.That(UIParticleRenderer.IsFinished(root, root), Is.False);
            Assert.That(UIParticleRenderer.IsFinished(sub, root), Is.False);
        }

        [Test]
        public void GetRootEmitter_NestedSubEmitters_ReturnsTopmostEmitter()
        {
            _root = new GameObject("Effect");
            var root = CreateSystem("Root", _root.transform, 0.2f, 1);
            var middle = CreateSystem("Middle", root.transform, 0.2f, 1);
            var leaf = CreateSystem("Leaf", middle.transform, 0.2f, 1);
            AddSubEmitter(root, middle);
            AddSubEmitter(middle, leaf);
            var list = new List<ParticleSystem> { root, middle, leaf };

            Assert.That(leaf.GetRootEmitter(list), Is.EqualTo(root));
            Assert.That(middle.GetRootEmitter(list), Is.EqualTo(root));
            Assert.That(root.GetRootEmitter(list), Is.EqualTo(root));
        }
    }
}
