import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import { createRouter, createMemoryHistory } from 'vue-router'

import App from '../App.vue'
import HomeView from '../views/HomeView.vue'
import { i18n, setLocale } from '../i18n'

async function mountApp() {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/', component: HomeView }],
  })
  router.push('/')
  await router.isReady()
  return mount(App, { global: { plugins: [router, i18n] } })
}

describe('App', () => {
  it('renders the home page in the selected language', async () => {
    setLocale('en')
    const wrapper = await mountApp()
    expect(wrapper.text()).toContain('Live quizzes, made easy.')

    await wrapper.get('select').setValue('tr')
    expect(wrapper.text()).toContain('Canlı quizler, çok kolay.')
  })
})
