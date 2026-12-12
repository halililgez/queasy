<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'

import { ApiError, errorCodeOf } from '@/api/errors'
import { quizzesApi } from '@/api/quizzes'
import type { QuestionInput, QuizInput } from '@/api/types'
import { optionBackgrounds, optionLetters } from '@/components/options'
import { useErrorText } from '@/composables/useErrorText'

// The server checks every rule (the same ones the game uses); these only shape the form.
const maxOptions = 4
const minOptions = 2
const timeLimits = [5, 10, 15, 20, 30, 45, 60]

const props = defineProps<{ id?: string }>()

const { t } = useI18n()
const errorText = useErrorText()
const router = useRouter()

const blankQuestion = (): QuestionInput => ({
  text: '',
  options: ['', ''],
  correctOptionIndex: 0,
  timeLimitSeconds: 20,
})

const quiz = ref<QuizInput>({ title: '', questions: [blankQuestion()] })
const loaded = ref(!props.id)
const saving = ref(false)
const error = ref<string | null>(null)
const fieldCodes = ref<Record<string, string[]>>({})

const isNew = computed(() => !props.id)

/** Validation codes for a field path such as `title` or `questions[2]` (and everything below it). */
function codesFor(path: string) {
  return Object.entries(fieldCodes.value)
    .filter(([key]) => key === path || key.startsWith(`${path}.`) || key.startsWith(`${path}[`))
    .flatMap(([, codes]) => codes)
    .filter((code, i, all) => all.indexOf(code) === i)
}

function addOption(question: QuestionInput) {
  if (question.options.length < maxOptions) question.options.push('')
}

function removeOption(question: QuestionInput, index: number) {
  if (question.options.length <= minOptions) return
  question.options.splice(index, 1)
  if (question.correctOptionIndex >= index && question.correctOptionIndex > 0)
    question.correctOptionIndex--
}

function move(index: number, by: -1 | 1) {
  const questions = quiz.value.questions
  const [question] = questions.splice(index, 1)
  questions.splice(index + by, 0, question!)
}

async function save() {
  saving.value = true
  error.value = null
  fieldCodes.value = {}
  try {
    if (props.id) await quizzesApi.update(props.id, quiz.value)
    else await quizzesApi.create(quiz.value)
    await router.push({ name: 'quizzes' })
  } catch (cause) {
    error.value = errorCodeOf(cause)
    if (cause instanceof ApiError) fieldCodes.value = cause.fieldCodes
  } finally {
    saving.value = false
  }
}

onMounted(async () => {
  if (!props.id) return
  try {
    const details = await quizzesApi.get(props.id)
    quiz.value = { title: details.title, questions: details.questions }
  } catch (cause) {
    error.value = errorCodeOf(cause)
  } finally {
    loaded.value = true
  }
})
</script>

<template>
  <form class="flex flex-col gap-10" novalidate @submit.prevent="save">
    <h1 class="text-4xl font-extrabold">
      {{ isNew ? t('host.editor.newTitle') : t('host.editor.editTitle') }}
    </h1>

    <p v-if="!loaded" class="text-ink/60">{{ t('common.loading') }}</p>

    <template v-else>
      <label class="flex flex-col gap-2 text-lg font-bold">
        {{ t('host.editor.quizTitle') }}
        <input
          v-model="quiz.title"
          maxlength="120"
          :placeholder="t('host.editor.quizTitlePlaceholder')"
          :aria-invalid="codesFor('title').length > 0"
          class="rounded-xl border-2 border-ink/15 bg-white px-4 py-3 text-2xl font-semibold focus:border-ink focus:outline-none aria-invalid:border-opt-a"
        />
        <span
          v-for="code in codesFor('title')"
          :key="code"
          class="text-sm font-semibold text-opt-a"
        >
          {{ errorText(code) }}
        </span>
      </label>

      <!-- Questions are played in this order, so they are numbered. -->
      <ol class="flex flex-col gap-8">
        <li
          v-for="(question, q) in quiz.questions"
          :key="q"
          class="flex flex-col gap-5 rounded-2xl border-2 bg-white p-5 sm:p-6"
          :class="codesFor(`questions[${q}]`).length ? 'border-opt-a' : 'border-ink/10'"
        >
          <div class="flex items-center gap-2">
            <h2 class="mr-auto text-xl font-extrabold">
              {{ t('host.editor.question', { n: q + 1 }) }}
            </h2>
            <button
              type="button"
              :disabled="q === 0"
              :aria-label="t('host.editor.moveUp')"
              class="rounded-lg px-2 py-1 text-ink/60 hover:text-ink disabled:opacity-25"
              @click="move(q, -1)"
            >
              ↑
            </button>
            <button
              type="button"
              :disabled="q === quiz.questions.length - 1"
              :aria-label="t('host.editor.moveDown')"
              class="rounded-lg px-2 py-1 text-ink/60 hover:text-ink disabled:opacity-25"
              @click="move(q, 1)"
            >
              ↓
            </button>
            <button
              type="button"
              :disabled="quiz.questions.length === 1"
              class="rounded-lg px-2 py-1 text-sm font-semibold text-ink/60 hover:text-opt-a disabled:opacity-25"
              @click="quiz.questions.splice(q, 1)"
            >
              {{ t('host.editor.removeQuestion') }}
            </button>
          </div>

          <label class="flex flex-col gap-1.5 font-semibold">
            {{ t('host.editor.questionText') }}
            <textarea
              v-model="question.text"
              rows="2"
              maxlength="300"
              class="resize-y rounded-xl border-2 border-ink/15 px-4 py-3 text-lg font-normal focus:border-ink focus:outline-none"
            />
          </label>

          <fieldset class="flex flex-col gap-3">
            <legend class="mb-1.5 font-semibold">{{ t('host.editor.options') }}</legend>
            <div v-for="(_, o) in question.options" :key="o" class="flex items-center gap-3">
              <label
                class="grid size-11 shrink-0 cursor-pointer place-items-center rounded-xl text-lg font-extrabold text-ink has-checked:ring-4 has-checked:ring-ink has-focus-visible:outline-3 has-focus-visible:outline-opt-c"
                :class="optionBackgrounds[o]"
                :title="t('host.editor.correct')"
              >
                <input
                  v-model="question.correctOptionIndex"
                  type="radio"
                  :name="`correct-${q}`"
                  :value="o"
                  class="sr-only"
                  :aria-label="`${t('host.editor.correct')}: ${optionLetters[o]}`"
                />
                <span aria-hidden="true">{{
                  question.correctOptionIndex === o ? '✓' : optionLetters[o]
                }}</span>
              </label>
              <input
                v-model="question.options[o]"
                maxlength="120"
                :aria-label="t('host.editor.option', { letter: optionLetters[o] })"
                class="min-w-0 flex-1 rounded-xl border-2 border-ink/15 px-4 py-2.5 focus:border-ink focus:outline-none"
              />
              <button
                type="button"
                :disabled="question.options.length <= minOptions"
                :aria-label="t('host.editor.removeOption', { letter: optionLetters[o] })"
                class="rounded-lg px-2 text-xl text-ink/50 hover:text-opt-a disabled:invisible"
                @click="removeOption(question, o)"
              >
                ×
              </button>
            </div>
            <button
              v-if="question.options.length < maxOptions"
              type="button"
              class="self-start rounded-lg px-1 font-semibold underline decoration-opt-b decoration-2 underline-offset-4"
              @click="addOption(question)"
            >
              {{ t('host.editor.addOption') }}
            </button>
          </fieldset>

          <label class="flex items-center gap-3 font-semibold">
            {{ t('host.editor.timeLimit') }}
            <select
              v-model.number="question.timeLimitSeconds"
              class="rounded-xl border-2 border-ink/15 bg-white px-3 py-2 font-normal focus:border-ink focus:outline-none"
            >
              <option v-for="seconds in timeLimits" :key="seconds" :value="seconds">
                {{ t('host.editor.seconds', { n: seconds }) }}
              </option>
            </select>
          </label>

          <ul
            v-if="codesFor(`questions[${q}]`).length"
            class="flex flex-col gap-1 text-sm font-semibold text-opt-a"
          >
            <li v-for="code in codesFor(`questions[${q}]`)" :key="code">{{ errorText(code) }}</li>
          </ul>
        </li>
      </ol>

      <button
        v-if="quiz.questions.length < 50"
        type="button"
        class="self-start rounded-xl border-2 border-dashed border-ink/30 px-5 py-3 font-bold hover:border-ink"
        @click="quiz.questions.push(blankQuestion())"
      >
        {{ t('host.editor.addQuestion') }}
      </button>

      <div
        class="sticky bottom-0 -mx-5 flex items-center gap-4 border-t border-ink/10 bg-paper/95 px-5 py-4 backdrop-blur"
      >
        <p v-if="error" role="alert" class="mr-auto font-semibold text-opt-a">
          {{ error === 'validation' ? t('host.editor.fixErrors') : errorText(error) }}
        </p>
        <button
          type="button"
          class="ml-auto rounded-xl px-4 py-3 font-semibold text-ink/70"
          @click="router.back()"
        >
          {{ t('common.cancel') }}
        </button>
        <button
          type="submit"
          :disabled="saving"
          class="rounded-xl bg-ink px-6 py-3 font-bold text-white disabled:opacity-50"
        >
          {{ saving ? t('common.saving') : t('common.save') }}
        </button>
      </div>
    </template>
  </form>
</template>
