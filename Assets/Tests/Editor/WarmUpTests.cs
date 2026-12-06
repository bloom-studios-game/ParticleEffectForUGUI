using Coffee.UIExtensions;
using NUnit.Framework;
using UnityEngine;
using ParticleUI = Coffee.UIExtensions.UIParticle;

namespace Coffee.UIParticle.Editor.Tests
{
    public class WarmUpTests
    {
        private GameObject _canvas;

        [SetUp]
        public void SetUp()
        {
            _canvas = new GameObject("Canvas", typeof(Canvas));
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvas);
        }

        private ParticleUI CreateInactiveEffect(out ParticleSystem ps)
        {
            var go = new GameObject("UIParticle", typeof(RectTransform));
            go.SetActive(false);
            go.transform.SetParent(_canvas.transform, false);
            var ui = go.AddComponent<ParticleUI>();
            ps = new GameObject("ParticleSystem").AddComponent<ParticleSystem>();
            ps.transform.SetParent(go.transform, false);
            return ui;
        }

        private static UIParticleRenderer[] Renderers(ParticleUI ui)
        {
            return ui.GetComponentsInChildren<UIParticleRenderer>(true);
        }

        [Test]
        public void WarmUp_Inactive_BuildsRenderersWithoutPlaying()
        {
            var ui = CreateInactiveEffect(out var ps);

            ui.WarmUp();

            Assert.That(Renderers(ui), Has.Length.EqualTo(1));
            Assert.That(ui.particles, Is.EquivalentTo(new[] { ps }));
            Assert.That(ps.isPlaying, Is.False);
            Assert.That(ui.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void WarmUp_ThenEnable_ReusesRenderers()
        {
            var ui = CreateInactiveEffect(out _);
            ui.WarmUp();
            var warmed = Renderers(ui);

            ui.gameObject.SetActive(true);

            Assert.That(Renderers(ui), Is.EqualTo(warmed));
        }
    }
}
