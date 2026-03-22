// i18n module — registers as Alpine.store('i18n') for reactivity
document.addEventListener('alpine:init', () => {
    Alpine.store('i18n', {
        lang: 'en',
        strings: {},
        loaded: false,

        async init(lang) {
            this.lang = lang || 'en';
            await this.loadLanguage(this.lang);
        },

        async loadLanguage(lang) {
            try {
                const res = await fetch(`/js/lang/${lang}.json`);
                if (res.ok) {
                    this.strings = await res.json();
                    this.lang = lang;
                    this.loaded = true;
                }
            } catch (e) {
                console.error('Failed to load language:', lang, e);
            }
        },

        t(key, params) {
            const keys = key.split('.');
            let val = this.strings;
            for (const k of keys) {
                if (val && typeof val === 'object' && k in val) {
                    val = val[k];
                } else {
                    return key;
                }
            }
            if (typeof val === 'string' && params) {
                for (const [pk, pv] of Object.entries(params)) {
                    val = val.replace(`{${pk}}`, pv);
                }
            }
            return typeof val === 'string' ? val : key;
        }
    });
});

// Global shortcut — reads from Alpine store
window.t = (key, params) => {
    const store = window.Alpine?.store('i18n');
    return store ? store.t(key, params) : key;
};
