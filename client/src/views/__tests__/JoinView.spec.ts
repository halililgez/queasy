import { flushPromises, mount } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createMemoryHistory, createRouter } from 'vue-router'

import { i18n, setLocale } from '@/i18n'
import { usePlayerGameStore } from '@/stores/playerGame'
import JoinView from '@/views/JoinView.vue'

async function mountJoin(path = '/') {
  const pinia = createPinia()
  setActivePinia(pinia)
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', name: 'home', component: JoinView },
      { path: '/play/:code', name: 'play', component: { template: '<p>playing</p>' } },
      { path: '/host', name: 'quizzes', component: { template: '<p>host</p>' } },
    ],
  })
  await router.push(path)
  await router.isReady()
  const wrapper = mount(JoinView, { global: { plugins: [router, i18n, pinia] } })
  return { wrapper, router }
}

describe('JoinView', () => {
  beforeEach(() => setLocale('en'))

  it('switches language', async () => {
    const { wrapper } = await mountJoin()
    expect(wrapper.text()).toContain('Join a game')

    await wrapper.get('button[lang="tr"]').trigger('click')
    expect(wrapper.text()).toContain('Oyuna katıl')
  })

  it('takes the room code from the link and keeps only digits', async () => {
    const { wrapper } = await mountJoin('/?code=12a34567')
    expect((wrapper.get('input[inputmode="numeric"]').element as HTMLInputElement).value).toBe(
      '123456',
    )
  })

  it('joins and moves to the game screen', async () => {
    const { wrapper, router } = await mountJoin('/?code=123456')
    const join = vi.spyOn(usePlayerGameStore(), 'join').mockResolvedValue()

    await wrapper.get('input[autocomplete="nickname"]').setValue('  Ada ')
    await wrapper.get('form').trigger('submit')
    await flushPromises()

    expect(join).toHaveBeenCalledWith('123456', 'Ada')
    expect(router.currentRoute.value.fullPath).toBe('/play/123456')
  })

  it('shows why joining failed', async () => {
    const { wrapper } = await mountJoin('/?code=123456')
    const store = usePlayerGameStore()
    vi.spyOn(store, 'join').mockImplementation(async () => {
      store.error = 'room.not_found'
      throw new Error('room.not_found')
    })

    await wrapper.get('input[autocomplete="nickname"]').setValue('Ada')
    await wrapper.get('form').trigger('submit')
    await flushPromises()

    expect(wrapper.get('[role="alert"]').text()).toBe('No game is running with that code.')
  })
})
