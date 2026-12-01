<script setup>
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import BaseButton from '../components/BaseButton.vue'
import TestimonyCard from '../components/TestimonyCard.vue'
import ImageWithFallback from '../components/ImageWithFallback.vue'
import { publicApiRequest } from '../services/apiClient'
const route = useRoute()
const copied = ref(false); const testimonies = ref([]); const detail = ref(null); const loading = ref(true); const loadError = ref(''); let requestSequence = 0
async function loadDetail(id) { const sequence = ++requestSequence; loading.value = true; loadError.value = ''; detail.value = null; try { const article = await publicApiRequest('/api/testimonies/' + id); if (sequence === requestSequence) detail.value = article } catch (error) { if (sequence === requestSequence) loadError.value = error.status === 404 ? '找不到這篇見證故事。' : error.status >= 500 ? '伺服器暫時無法使用，請稍後再試。' : error.status === 0 ? '目前無法連線至公開內容服務。' : error.message } finally { if (sequence === requestSequence) loading.value = false } }
onMounted(async () => { try { const result = await publicApiRequest('/api/testimonies?page=1&pageSize=50'); if (!Array.isArray(result?.items)) throw new Error('公開文章資料格式不正確。'); testimonies.value = result.items } catch (error) { if (!loadError.value) loadError.value = error.message } })
watch(() => route.params.id, (id) => { loadDetail(id); window.scrollTo({ top: 0, behavior: 'smooth' }) }, { immediate: true })
const index = computed(() =>
  testimonies.value.findIndex(
    (t) => t.id === Number(route.params.id)
  )
)
const item = computed(() => detail.value)
const previous = computed(() => index.value > 0 ? testimonies.value[index.value - 1] : null)
const next = computed(() => index.value >= 0 && index.value < testimonies.value.length - 1 ? testimonies.value[index.value + 1] : null)
const recommendations = computed(() => item.value ? testimonies.value.filter(t => t.id !== item.value.id).sort((a, b) => (b.category === item.value.category) - (a.category === item.value.category)).slice(0, 3) : [])
async function copyLink() { try { await navigator.clipboard.writeText(window.location.href) } catch { const el = document.createElement('textarea'); el.value = window.location.href; document.body.appendChild(el); el.select(); document.execCommand('copy'); el.remove() } copied.value = true; setTimeout(() => copied.value = false, 2200) }
</script>
<template>
  <section v-if="loading" class="not-found"><div><p>載入見證故事中…</p></div></section>
  <section v-else-if="loadError" class="not-found"><div><h1>暫時無法載入見證故事</h1><p>{{ loadError }}</p></div></section>
  <article v-else-if="item" class="detail">
    <header class="detail-header">
      <div class="narrow">
        <RouterLink to="/testimonies" class="back">← 返回見證列表</RouterLink><span class="tag">{{ item.category }}</span>
        <h1>{{ item.title }}</h1>
        <div class="byline"><span>{{ item.author }}</span><time>{{ item.date }}</time></div>
      </div>
    </header>
    <div class="container hero-image">
      <ImageWithFallback :src="item.image" :alt="item.title" eager />
    </div>
    <div class="narrow article-body">
      <blockquote>{{ item.excerpt }}</blockquote>
      <p v-for="(paragraph, i) in item.content" :key="i">{{ paragraph }}</p>
      <div class="share"><span>分享這篇故事</span><button type="button" @click="copyLink">⛓ {{ copied ? '連結已複製！' : '複製連結'
          }}</button></div>
    </div>
    <nav class="container story-nav" aria-label="上一篇與下一篇">
      <RouterLink v-if="previous" :to="`/testimonies/${previous.id}`"><small>← 上一篇</small><strong>{{ previous.title
          }}</strong></RouterLink><span v-else></span>
      <RouterLink v-if="next" :to="`/testimonies/${next.id}`"><small>下一篇 →</small><strong>{{ next.title }}</strong>
      </RouterLink>
    </nav>
    <section class="section recommendations">
      <div class="container">
        <h2>也許你也想讀</h2>
        <div>
          <TestimonyCard v-for="story in recommendations" :key="story.id" :testimony="story" />
        </div>
      </div>
    </section>
  </article>
  <section v-else class="not-found">
    <div><span>404</span>
      <h1>找不到這篇見證故事</h1>
      <p>它可能已經移動，或網址不小心多了一個字。</p>
      <BaseButton to="/testimonies">回到見證列表</BaseButton>
    </div>
  </section>
</template>
<style scoped>
.detail-header {
  padding: clamp(9rem, 14vw, 11rem) 1rem 3rem;
  text-align: center;
  background: var(--color-cream);
}

.narrow {
  width: min(100% - 2rem, 780px);
  margin-inline: auto;
}

.back {
  display: inline-block;
  min-height: 44px;
  color: var(--color-teal);
  font-weight: 700;
}

.tag {
  display: block;
  width: max-content;
  margin: 1.2rem auto .8rem;
  padding: .35rem .75rem;
  border-radius: 999px;
  color: var(--color-teal-dark);
  background: var(--color-yellow-light);
  font-size: .8rem;
  font-weight: 800;
}

.detail-header h1 {
  color: var(--color-teal-dark);
  font-size: var(--fs-h1);
  line-height: 1.2;
}

.byline {
  display: flex;
  justify-content: center;
  gap: 1rem;
  margin-top: 1rem;
  color: var(--color-text-light);
}

.hero-image {
  width: min(100%, 760px);
  height: 360px;
  margin: 3rem auto 0;
  overflow: hidden;
  border-radius: var(--radius-xl);
  box-shadow: var(--shadow-lg);
}

.article-body {
  padding: clamp(3rem, 7vw, 6rem) 0;
}

.article-body blockquote {
  margin-bottom: 2.4rem;
  padding-left: 1.5rem;
  border-left: 5px solid var(--color-yellow);
  color: var(--color-teal-dark);
  font-size: clamp(1.25rem, 2.2vw, 1.65rem);
  font-weight: 700;
  line-height: 1.7;
}

.article-body>p {
  margin: 1.3rem 0;
  color: var(--color-text);
  font-size: 1.08rem;
  line-height: 2;
}

.share {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-top: 3rem;
  padding-top: 1.5rem;
  border-top: 1px solid #dfe4e2;
  color: var(--color-teal-dark);
  font-weight: 700;
}

.share button {
  min-height: 44px;
  padding: .6rem 1rem;
  border: 1px solid var(--color-teal);
  border-radius: 999px;
  color: var(--color-teal);
  background: white;
  cursor: pointer;
}

.story-nav {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 1rem;
  padding-bottom: clamp(3rem, 6vw, 5rem);
}

.story-nav a {
  display: flex;
  flex-direction: column;
  padding: 1.5rem;
  border-radius: var(--radius-md);
  background: var(--color-purple-light);
}

.story-nav a:last-child {
  text-align: right;
}

.story-nav small {
  color: var(--color-purple);
}

.story-nav strong {
  margin-top: .4rem;
  color: var(--color-teal-dark);
}

.recommendations {
  background: var(--color-cream);
}

.recommendations h2 {
  margin-bottom: 2rem;
  color: var(--color-teal-dark);
  font-size: var(--fs-h2);
}

.recommendations .container>div {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 1.4rem;
}

.not-found {
  min-height: 80vh;
  display: grid;
  place-items: center;
  padding: 8rem 1rem;
  text-align: center;
  background: var(--color-cream);
}

.not-found span {
  color: var(--color-purple);
  font-size: 4rem;
  font-weight: 900;
}

.not-found h1 {
  margin: .4rem 0;
  color: var(--color-teal-dark);
}

.not-found p {
  margin-bottom: 1.5rem;
  color: var(--color-text-light);
}

@media(max-width:767px) {
  .recommendations .container>div {
    grid-template-columns: 1fr
  }

  .story-nav {
    grid-template-columns: 1fr
  }

  .story-nav a:last-child {
    text-align: left
  }

  .hero-image {
    height: 220px;
    width: 100%;
    border-radius: 20px
  }

  .share {
    align-items: flex-start;
    flex-direction: column;
    gap: 1rem
  }
}
</style>
