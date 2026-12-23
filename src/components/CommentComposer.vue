<template>
    <div class="comment-composer">
        <el-avatar :size="44" :src="composerAvatarUrl" class="composer-avatar">
            {{ composerAvatarInitial }}
        </el-avatar>
        <div class="composer-card">
            <el-input
                ref="inputRef"
                v-model="draft"
                class="composer-input"
                type="textarea"
                :rows="expanded ? 3 : 1"
                resize="none"
                :placeholder="placeholder"
                :maxlength="maxLength"
                :disabled="submitting"
                @focus="focused = true"
                @blur="focused = false"
                @keydown.ctrl.enter="submit"
                @keydown.meta.enter="submit"
            />
            <div class="composer-footer">
                <span class="composer-counter">还能输入{{ remainingLength }}个字符</span>
                <el-button type="primary" :loading="submitting" :disabled="!draft.trim()" @click="submit">
                    {{ submitLabel }}
                </el-button>
            </div>
        </div>
    </div>
</template>

<script setup lang="ts">
import { computed, nextTick, onMounted, ref } from 'vue';
import type { InputInstance } from 'element-plus';
import { getSource } from '../modules/Request';
import stateStorage from '../modules/StateStorage';
import type { User } from '../api/user';

const props = withDefaults(defineProps<{
    placeholder?: string;
    submitLabel?: string;
    maxLength?: number;
    submitting?: boolean;
    autofocus?: boolean;
}>(), {
    placeholder: '说说你的看法，或者提个问题',
    submitLabel: '评论',
    maxLength: 1000,
    submitting: false,
    autofocus: false,
});

const emit = defineEmits<{
    submit: [content: string];
}>();

const draft = defineModel<string>({ default: '' });

const currentUser = stateStorage.get<User>('User');
const composerAvatarUrl = resolveAvatarUrl(currentUser?.avatar);
const composerAvatarInitial = (currentUser?.nickname || '?').slice(0, 1);
const inputRef = ref<InputInstance>();
const focused = ref(false);
const expanded = computed(() => focused.value || draft.value.length > 0);
const remainingLength = computed(() => Math.max(0, props.maxLength - draft.value.length));

onMounted(async () => {
    if (!props.autofocus) return;
    await nextTick();
    focused.value = true;
    inputRef.value?.focus();
});

function resolveAvatarUrl(value?: string | null) {
    if (!value) return undefined;
    if (/^(https?:)?\/\//.test(value) || value.startsWith('data:') || value.startsWith('blob:')) {
        return value;
    }
    return getSource(value.replace(/^\/+/, ''), 'Images');
}

function submit() {
    if (props.submitting) return;
    const content = draft.value.trim();
    if (!content) return;
    emit('submit', content);
}
</script>

<style scoped>
.comment-composer {
    display: flex;
    gap: 16px;
    user-select: none;
}

.composer-avatar {
    flex: none;
    background: #e9e2d5;
    color: #766b58;
    font-weight: 600;
    overflow: hidden;
}

.composer-avatar :deep(img) {
    display: block;
    width: 100%;
    height: 100%;
    object-fit: cover;
    border-radius: 50%;
}

.composer-card {
    flex: 1;
    min-width: 0;
    padding: 14px 16px 12px;
    border-radius: 12px;
    background: #f5f6f8;
}

.composer-input :deep(.el-textarea__inner) {
    padding: 0;
    border: 0;
    border-radius: 0;
    background: transparent;
    box-shadow: none;
    color: #30343a;
    font-size: 15px;
    line-height: 1.7;
    resize: none;
    overflow-y: auto;
    scrollbar-width: thin;
    user-select: text;
}

.composer-input :deep(.el-textarea__inner::placeholder) {
    color: #9aa0a9;
}

.composer-footer {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 12px;
    margin-top: 10px;
}

.composer-counter {
    color: #9298a1;
    font-size: 14px;
}

@media (max-width: 600px) {
    .comment-composer {
        gap: 10px;
    }
}
</style>
