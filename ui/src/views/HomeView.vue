<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useOrganizationStore } from '@/stores/organization.store'
import { useCompanyInfo } from '@/composables/useCompanyInfo'
import { getPlans } from '@/services/plan.service'
import { formatPrice, formatSpeed } from '@/types/plan.types'
import type { PlanSummary } from '@/types/plan.types'

const org = useOrganizationStore()
const { companyName, companyShortName } = useCompanyInfo()
const featuredPlans = ref<PlanSummary[]>([])
const plansLoading = ref(true)

onMounted(async () => {
  try {
    featuredPlans.value = (await getPlans()).slice(0, 3)
  } finally {
    plansLoading.value = false
  }
})
</script>

<template>
  <div class="home-shell">
    <section class="hero" aria-labelledby="home-heading">
      <img src="/celullar_tower_connections.png" alt="Connected communications towers serving a community" class="hero__image" />
      <div class="hero__shade"></div>
      <div class="hero__content">
        <p class="hero__eyebrow">Internet service · {{ companyShortName }}</p>
        <h1 id="home-heading">{{ companyName }}</h1>
        <p class="hero__tagline">{{ org.tagline || 'Reliable connectivity for homes and businesses.' }}</p>
        <div class="hero__actions">
          <router-link to="/plans" class="button button--primary">View internet plans</router-link>
          <router-link to="/contact" class="button button--secondary">Contact us</router-link>
        </div>
      </div>
      <a href="#plans" class="hero__cue" aria-label="Explore available plans"><span>Available plans</span><span aria-hidden="true">↓</span></a>
    </section>

    <section id="plans" class="plans-band" aria-labelledby="plans-heading">
      <div class="section-inner">
        <div class="section-heading reveal">
          <div><p class="kicker">Choose your connection</p><h2 id="plans-heading">Internet plans</h2></div>
          <p>Compare download and upload speeds, billing cycles, and prices.</p>
        </div>
        <div v-if="plansLoading" class="plans-status" role="status">Loading plans...</div>
        <div v-else-if="featuredPlans.length" class="plan-grid">
          <article v-for="(plan, index) in featuredPlans" :key="plan.id" class="plan-card reveal" :style="{ '--delay': `${index * 90}ms` }">
            <div class="plan-card__topline"><span>{{ plan.billingCycle }}</span><span>{{ formatSpeed(plan.bandwidthDownKbps) }} down</span></div>
            <h3>{{ plan.name }}</h3>
            <p v-if="plan.description" class="plan-card__description">{{ plan.description }}</p>
            <div class="plan-card__price">{{ formatPrice(plan.priceCents) }}</div>
            <dl>
              <div><dt>Download</dt><dd>{{ formatSpeed(plan.bandwidthDownKbps) }}</dd></div>
              <div><dt>Upload</dt><dd>{{ formatSpeed(plan.bandwidthUpKbps) }}</dd></div>
              <div><dt>Devices</dt><dd>{{ plan.maxDevices }}</dd></div>
            </dl>
            <router-link to="/plans" class="plan-card__link">View plan details <span aria-hidden="true">→</span></router-link>
          </article>
        </div>
        <div v-else class="plans-status"><p>No plans available at the moment.</p><router-link to="/contact">Contact us</router-link></div>
      </div>
    </section>

    <section class="operations-band" aria-labelledby="operations-heading">
      <div class="section-inner operations-grid">
        <div class="operations-copy reveal">
          <p class="kicker">From office to customer</p>
          <h2 id="operations-heading">The network behind every connection</h2>
          <p class="operations-intro">Devices, cables, installation tasks, and maintenance records are managed as one connected field workflow.</p>
          <ol class="workflow" aria-label="Connection workflow">
            <li><span>01</span><div><strong>Map the network</strong><p>Office, customer, device, and cable locations share one network map.</p></div></li>
            <li><span>02</span><div><strong>Run installations</strong><p>Technicians receive assigned work with locations, equipment, and expected dates.</p></div></li>
            <li><span>03</span><div><strong>Keep service history</strong><p>Maintenance notes and audit records preserve what changed and who handled it.</p></div></li>
          </ol>
        </div>
        <figure class="operations-image reveal">
          <img src="/workers_installation.png" alt="Technicians installing a network connection" />
          <figcaption>Installation and maintenance work, tracked from point A to point B.</figcaption>
        </figure>
      </div>
    </section>

    <section class="contact-band">
      <div class="section-inner contact-row reveal">
        <div><p class="kicker">Get connected</p><h2>Find the plan that fits.</h2></div>
        <div class="contact-actions">
          <router-link to="/plans" class="button button--dark">Browse all plans</router-link>
          <router-link to="/contact" class="text-link">Talk to {{ companyShortName }} <span aria-hidden="true">→</span></router-link>
        </div>
      </div>
    </section>
  </div>
</template>

<style scoped>
.home-shell { --ink: #10231f; --paper: #f4f7f1; --signal: #b9f227; --line: rgba(16, 35, 31, 0.16); width: 100vw; margin: -3rem calc(50% - 50vw) 0; color: var(--ink); color-scheme: light; font-family: Verdana, Geneva, sans-serif; }
.section-inner { width: min(72rem, calc(100% - 2rem)); margin: 0 auto; }
.hero { position: relative; min-height: min(76vh, 44rem); overflow: hidden; display: flex; align-items: flex-end; background: #153b35; }
.hero__image, .hero__shade { position: absolute; inset: 0; width: 100%; height: 100%; }
.hero__image { object-fit: cover; }
.hero__shade { background: linear-gradient(90deg, rgba(5, 24, 23, 0.93) 0%, rgba(5, 24, 23, 0.7) 48%, rgba(5, 24, 23, 0.12) 100%); }
.hero__content { position: relative; z-index: 1; width: min(72rem, calc(100% - 2rem)); margin: 0 auto; padding: 5rem 0 6.5rem; color: white; animation: rise 700ms ease-out both; }
.hero__eyebrow, .kicker { margin: 0 0 1rem; font-size: 0.72rem; font-weight: 700; letter-spacing: 0; text-transform: uppercase; }
.hero__eyebrow { color: var(--signal); }
.hero h1, .section-heading h2, .operations-copy h2, .contact-row h2 { margin: 0; font-family: Georgia, Cambria, serif; font-weight: 700; letter-spacing: 0; }
.hero h1 { max-width: 13ch; font-size: clamp(3.25rem, 8vw, 6.75rem); line-height: 0.92; }
.hero__tagline { max-width: 36rem; margin: 1.5rem 0 0; color: rgba(255, 255, 255, 0.82); font-size: clamp(1rem, 2vw, 1.25rem); line-height: 1.65; }
.hero__actions { display: flex; flex-wrap: wrap; gap: 0.75rem; margin-top: 2rem; }
.button { display: inline-flex; min-height: 3rem; align-items: center; justify-content: center; padding: 0.75rem 1.25rem; border-radius: 0.35rem; font-size: 0.86rem; font-weight: 700; text-decoration: none; transition: transform 180ms ease, background 180ms ease; }
.button:hover { transform: translateY(-2px); }
.button--primary { background: var(--signal); color: #10231f; }
.button--secondary { border: 1px solid rgba(255, 255, 255, 0.5); color: white; background: rgba(5, 24, 23, 0.25); }
.button--dark { background: var(--ink); color: white; }
.hero__cue { position: absolute; z-index: 2; right: max(1rem, calc((100vw - 72rem) / 2)); bottom: 1.5rem; display: flex; gap: 0.75rem; color: white; font-size: 0.75rem; font-weight: 700; text-decoration: none; }
.plans-band { padding: 5.5rem 0 6rem; background: var(--paper); }
.section-heading { display: flex; align-items: end; justify-content: space-between; gap: 2rem; margin-bottom: 2rem; }
.section-heading h2, .operations-copy h2, .contact-row h2 { font-size: clamp(2.25rem, 5vw, 4rem); line-height: 1.02; }
.section-heading > p { max-width: 30rem; margin: 0; color: #5f6f69; line-height: 1.6; }
.kicker { color: #397464; }
.plan-grid { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); border-block: 1px solid var(--line); }
.plan-card { min-width: 0; padding: 1.75rem; border-right: 1px solid var(--line); animation-delay: var(--delay); }
.plan-card:last-child { border-right: 0; }
.plan-card__topline { display: flex; justify-content: space-between; gap: 1rem; color: #397464; font-size: 0.7rem; font-weight: 700; text-transform: uppercase; }
.plan-card h3 { margin: 2rem 0 0.65rem; font-family: Georgia, Cambria, serif; font-size: 1.75rem; line-height: 1.1; }
.plan-card__description { min-height: 3rem; margin: 0; color: #68756f; font-size: 0.82rem; line-height: 1.5; }
.plan-card__price { margin: 1.5rem 0; font-family: Georgia, Cambria, serif; font-size: 2rem; font-weight: 700; }
.plan-card dl { margin: 0 0 1.75rem; }
.plan-card dl div { display: flex; justify-content: space-between; gap: 1rem; padding: 0.65rem 0; border-top: 1px solid var(--line); font-size: 0.78rem; }
.plan-card dt { color: #68756f; }
.plan-card dd { margin: 0; font-weight: 700; }
.plan-card__link, .text-link { color: var(--ink); font-size: 0.8rem; font-weight: 700; text-decoration: none; }
.plan-card__link span, .text-link span { display: inline-block; margin-left: 0.35rem; transition: transform 180ms ease; }
.plan-card__link:hover span, .text-link:hover span { transform: translateX(4px); }
.plans-status { padding: 3rem 0; border-top: 1px solid var(--line); color: #68756f; }
.plans-status a { color: var(--ink); font-weight: 700; }
.operations-band { padding: 6rem 0; background: #dceadf; }
.operations-grid { display: grid; grid-template-columns: 1fr 0.9fr; align-items: center; gap: clamp(3rem, 8vw, 7rem); }
.operations-intro { margin: 1.5rem 0 2rem; color: #435850; line-height: 1.7; }
.workflow { list-style: none; margin: 0; padding: 0; border-top: 1px solid var(--line); }
.workflow li { display: grid; grid-template-columns: 2.5rem 1fr; gap: 1rem; padding: 1.2rem 0; border-bottom: 1px solid var(--line); }
.workflow li > span { color: #397464; font-size: 0.72rem; font-weight: 700; }
.workflow strong { display: block; margin-bottom: 0.3rem; }
.workflow p { margin: 0; color: #52655e; font-size: 0.8rem; line-height: 1.55; }
.operations-image { margin: 0; }
.operations-image img { width: 100%; aspect-ratio: 4 / 5; object-fit: cover; display: block; filter: saturate(0.8) contrast(1.04); }
.operations-image figcaption { padding-top: 0.75rem; color: #52655e; font-size: 0.72rem; line-height: 1.5; }
.contact-band { padding: 4rem 0; background: var(--signal); }
.contact-row { display: flex; align-items: center; justify-content: space-between; gap: 2rem; }
.contact-row h2 { font-size: clamp(2rem, 5vw, 3.5rem); }
.contact-actions { display: flex; align-items: center; gap: 1.5rem; }
.reveal { animation: rise 650ms ease-out both; }
@keyframes rise { from { opacity: 0; transform: translateY(18px); } to { opacity: 1; transform: translateY(0); } }
:global(.dark) .home-shell { --ink: #edf5ef; --line: rgba(237, 245, 239, 0.16); color-scheme: dark; }
:global(.dark) .plans-band { background: #111b19; color: var(--ink); }
:global(.dark) .operations-band { background: #17302a; color: var(--ink); }
:global(.dark) .section-heading > p, :global(.dark) .plan-card__description, :global(.dark) .plan-card dt, :global(.dark) .operations-intro, :global(.dark) .workflow p, :global(.dark) .operations-image figcaption { color: #a9bbb4; }
:global(.dark) .plan-card__link, :global(.dark) .plans-status a { color: var(--ink); }
@media (max-width: 800px) {
  .home-shell { margin-top: -2rem; }
  .hero { min-height: 40rem; }
  .hero__shade { background: linear-gradient(0deg, rgba(5, 24, 23, 0.96) 0%, rgba(5, 24, 23, 0.56) 70%, rgba(5, 24, 23, 0.2) 100%); }
  .hero__content { padding: 12rem 0 5rem; }
  .hero__cue { display: none; }
  .section-heading, .contact-row { align-items: flex-start; flex-direction: column; }
  .plan-grid { grid-template-columns: 1fr; }
  .plan-card { border-right: 0; border-bottom: 1px solid var(--line); }
  .plan-card:last-child { border-bottom: 0; }
  .operations-grid { grid-template-columns: 1fr; }
  .operations-image { order: -1; }
  .operations-image img { aspect-ratio: 16 / 10; }
}
@media (max-width: 480px) {
  .hero h1 { font-size: 3.15rem; overflow-wrap: anywhere; }
  .hero__actions, .contact-actions { width: 100%; align-items: stretch; flex-direction: column; }
  .button { width: 100%; }
}
@media (prefers-reduced-motion: reduce) { .hero__content, .reveal { animation: none; } .button, .plan-card__link span, .text-link span { transition: none; } }
</style>