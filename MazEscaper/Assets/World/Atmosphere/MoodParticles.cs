using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: cząstki nastroju (ogień, dym, mgła, śnieg, kurz): po końcu nastroju dogasają same.
    /// Zmienia: tylko własne cząstki. Używane przez: SettlementAtmosphere.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class MoodParticles : MoodEffect
    {
        private ParticleSystem particles;

        private void Awake()
        {
            particles = GetComponent<ParticleSystem>();
        }

        protected override void Show(bool visible, bool atOnce)
        {
            if (visible)
            {
                // Od razu tak gęste, jakby trwały od dawna.
                if (atOnce)
                    particles.Simulate(particles.main.startLifetime.constantMax, true, true);
                particles.Play(true);
            }
            else
            {
                particles.Stop(true, atOnce ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}
