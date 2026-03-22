// ============================================================
// FBC.GoogleContactsOrganizer — Main Alpine.js Application
// ============================================================

function showToast(message, type = 'success') {
    const id = 'toast-' + Date.now();
    const html = `
        <div id="${id}" class="toast align-items-center text-bg-${type} border-0" role="alert">
            <div class="d-flex">
                <div class="toast-body">${message}</div>
                <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>
            </div>
        </div>`;
    document.getElementById('toast-container').insertAdjacentHTML('beforeend', html);
    const toast = new bootstrap.Toast(document.getElementById(id), { delay: 4000 });
    toast.show();
}

async function apiFetch(url, options = {}) {
    const res = await fetch(url, {
        headers: { 'Content-Type': 'application/json' },
        ...options
    });
    if (!res.ok) {
        const text = await res.text();
        showToast(text || 'An error occurred', 'danger');
        throw new Error(text);
    }
    if (res.status === 204) return null;
    const ct = res.headers.get('content-type') || '';
    if (ct.includes('json')) return res.json();
    return res;
}

function app() {
    return {
        // --- State ---
        currentPage: 'contacts',
        currentLang: 'en',
        isAuthenticated: false,
        connectedEmail: '',
        loading: false,
        saving: false,

        // Contacts
        contacts: [],
        filteredContacts: [],
        filteredCount: null,
        selectedContacts: [],
        labels: [],
        table: null,

        // Column management
        allColumns: [
            { key: 'firstName', field: 'firstName' },
            { key: 'middleName', field: 'middleName' },
            { key: 'lastName', field: 'lastName' },
            { key: 'honorificPrefix', field: 'honorificPrefix' },
            { key: 'honorificSuffix', field: 'honorificSuffix' },
            { key: 'phones', field: 'phoneNumbers' },
            { key: 'emails', field: 'emails' },
            { key: 'organization', field: 'organization' },
            { key: 'jobTitle', field: 'jobTitle' },
            { key: 'addresses', field: 'addresses' },
            { key: 'birthday', field: 'birthday' },
            { key: 'notes', field: 'notes' },
            { key: 'labels', field: 'labels' },
            { key: 'nickname', field: 'nickname' },
            { key: 'urls', field: 'urls' },
            { key: 'relations', field: 'relations' },
            { key: 'gender', field: 'gender' },
            { key: 'occupations', field: 'occupations' },
            { key: 'events', field: 'events' },
            { key: 'imClients', field: 'imClients' },
            { key: 'sipAddresses', field: 'sipAddresses' },
            { key: 'externalIds', field: 'externalIds' },
            { key: 'userDefined', field: 'userDefined' },
            { key: 'fileAs', field: 'fileAs' },
            { key: 'locations', field: 'locations' },
            { key: 'calendarUrls', field: 'calendarUrls' },
            { key: 'clientData', field: 'clientData' },
            { key: 'miscKeywords', field: 'miscKeywords' }
        ],
        visibleColumns: ['firstName', 'lastName', 'phones'],

        // Filters
        activeFilter: null,
        selectedFilterLabels: [],

        // Label modal
        labelModalTab: 'add',
        labelsToAdd: [],
        labelsToRemove: [],
        newLabelName: '',
        labelProcessing: false,

        // Split modal
        splitOptions: {
            copyFields: true,
            keepLabels: true,
            addExtraLabel: false,
            extraLabelRn: '',
            newLabelName: ''
        },
        splitProcessing: false,

        // Export modal
        exportOptions: {
            format: 'csv',
            fields: ['firstName', 'lastName', 'phones'],
            includeHeader: true,
            extraPadding: 2
        },
        exporting: false,

        // Label management modal
        manageLabelNewName: '',

        // Phone clean modal
        phoneCleanChars: [],       // [{char, label, checked}]
        phoneCleanProcessing: false,

        // Phone type modal
        phoneTypeFilter: '',        // selected phone type for filtering
        allPhoneTypes: [],          // detected types [{type, count}]
        phoneTypeNewType: 'mobile', // target type for bulk change
        phoneTypeCustomType: '',    // custom type input
        phoneTypeProcessing: false,

        // Phone prefix modal
        phonePrefixMode: 'ifMissing',  // 'ifMissing' | 'always'
        phonePrefixValue: '',
        phonePrefixProcessing: false,

        // Phone filters
        phoneStartsWith: '',
        phoneEndsWith: '',
        phoneLengthFilter: '',      // '' or a number string

        // Find & Replace modal
        findReplace: {
            field: 'phone',
            find: '',
            replace: '',
            caseSensitive: false,
            wholeField: false
        },
        findReplaceProcessing: false,

        // Bulk progress
        bulkProgress: null,         // {current, total, currentName} or null
        _progressSource: null,      // EventSource for SSE

        // Edit panel
        editNewLabelName: '',
        editContact: null,
        editPanelOpen: false,
        editForm: {
            firstName: '', middleName: '', lastName: '',
            honorificPrefix: '', honorificSuffix: '',
            phoneNumbers: [], emails: [], addresses: [],
            organization: '', jobTitle: '', notes: '',
            birthday: '', nickname: '',
            urls: [], relations: [],
            gender: '', occupations: [], events: [],
            imClients: [], sipAddresses: [], externalIds: [],
            userDefined: [], fileAs: '', locations: [],
            calendarUrls: [], clientData: [], miscKeywords: [],
            labelsToAdd: [], labelsToRemove: []
        },
        editSaving: false,

        // Settings
        settingsForm: { clientId: '', clientSecret: '', authMode: 'desktop' },
        redirectUri: '',
        connecting: false,

        // --- Init ---
        async init() {
            await this.loadPreferences();
            await this.$store.i18n.init(this.currentLang);

            const params = new URLSearchParams(window.location.search);
            if (params.get('auth') === 'success') {
                showToast(t('toast.authSuccess'), 'success');
                window.history.replaceState({}, '', '/');
            } else if (params.get('auth') === 'error') {
                showToast(t('toast.authError', { message: params.get('message') || '' }), 'danger');
                window.history.replaceState({}, '', '/');
            }

            await this.checkAuth();
            await this.loadSettings();
            this.redirectUri = window.location.origin + '/api/auth/callback';

            // Load cached contacts (no Google API call)
            if (this.isAuthenticated) {
                await this.loadContacts();
            }

            this.$nextTick(() => this.buildTable());
        },

        // --- Preferences ---
        async loadPreferences() {
            try {
                const prefs = await apiFetch('/api/view-preferences');
                if (prefs.VisibleColumns) this.visibleColumns = JSON.parse(prefs.VisibleColumns);
                if (prefs.Language) this.currentLang = prefs.Language;
                if (prefs.ExportFields) this.exportOptions.fields = JSON.parse(prefs.ExportFields);
            } catch { /* use defaults */ }
        },

        async savePreferences() {
            try {
                await apiFetch('/api/view-preferences', {
                    method: 'PUT',
                    body: JSON.stringify({
                        preferences: {
                            VisibleColumns: JSON.stringify(this.visibleColumns),
                            Language: this.currentLang,
                            ExportFields: JSON.stringify(this.exportOptions.fields)
                        }
                    })
                });
            } catch { /* silently fail */ }
        },

        // --- Language ---
        async switchLanguage(lang) {
            this.currentLang = lang;
            await this.$store.i18n.loadLanguage(lang);
            this.savePreferences();
            if (this.table) {
                this.buildTable();
                if (this.contacts.length > 0) this.table.setData(this.getTableData());
            }
        },

        // --- Auth ---
        async checkAuth() {
            try {
                const result = await apiFetch('/api/auth/status');
                this.isAuthenticated = result.isAuthenticated;
                this.connectedEmail = result.email || '';
            } catch {
                this.isAuthenticated = false;
                this.connectedEmail = '';
            }
        },

        async connectGoogle() {
            if (this.settingsForm.authMode === 'desktop') {
                this.connecting = true;
                try {
                    await apiFetch('/api/auth/desktop', { method: 'POST' });
                    await this.checkAuth();
                    showToast(t('toast.authSuccess'), 'success');
                    await this.fetchContacts();
                } catch { /* error shown by apiFetch */ }
                this.connecting = false;
            } else {
                window.location.href = '/api/auth/start';
            }
        },

        async disconnectGoogle() {
            if (!confirm(t('confirm.disconnect'))) return;
            await apiFetch('/api/auth/disconnect', { method: 'POST' });
            this.isAuthenticated = false;
            this.connectedEmail = '';
            this.contacts = [];
            if (this.table) this.table.clearData();
            showToast(t('toast.disconnected'), 'info');
        },

        // --- Settings ---
        async loadSettings() {
            try {
                const settings = await apiFetch('/api/settings');
                this.settingsForm.clientId = settings.ClientId || '';
                this.settingsForm.clientSecret = '';
                this.settingsForm.authMode = settings.AuthMode || 'desktop';
            } catch { /* ignore */ }
        },

        async saveSettings() {
            this.saving = true;
            try {
                await apiFetch('/api/settings', {
                    method: 'PUT',
                    body: JSON.stringify({
                        clientId: this.settingsForm.clientId,
                        clientSecret: this.settingsForm.clientSecret || undefined,
                        authMode: this.settingsForm.authMode
                    })
                });
                showToast(t('settings.saved'), 'success');
            } catch { /* error shown by apiFetch */ }
            this.saving = false;
        },

        // --- Contacts ---
        // Load from DB cache (fast, no Google call)
        async loadContacts() {
            this.loading = true;
            try {
                this.contacts = await apiFetch('/api/contacts');
                this.labels = await apiFetch('/api/labels');
                this.scanPhoneTypes();
                this.applyFilter(this.activeFilter || 'all');
            } catch { /* error shown by apiFetch */ }
            this.loading = false;
        },

        // Fetch fresh from Google API + cache to DB
        async fetchContacts() {
            this.loading = true;
            try {
                this.contacts = await apiFetch('/api/contacts/fetch', { method: 'POST' });
                this.labels = await apiFetch('/api/labels');
                this.scanPhoneTypes();
                this.applyFilter(this.activeFilter || 'all');
                showToast(t('toast.contactsFetched'), 'success');
            } catch { /* error shown by apiFetch */ }
            this.loading = false;
        },

        getTableData() {
            return this.filteredContacts.map(c => ({
                resourceName: c.resourceName,
                etag: c.etag,
                firstName: c.firstName,
                middleName: c.middleName,
                lastName: c.lastName,
                honorificPrefix: c.honorificPrefix,
                honorificSuffix: c.honorificSuffix,
                displayName: c.displayName,
                phoneNumbers: c.phoneNumbers || [],
                emails: c.emails || [],
                organization: c.organization,
                jobTitle: c.jobTitle,
                addresses: c.addresses || [],
                birthday: c.birthday,
                notes: c.notes,
                labels: c.labels || [],
                nickname: c.nickname,
                urls: c.urls || [],
                relations: c.relations || [],
                photoUrl: c.photoUrl,
                gender: c.gender,
                occupations: c.occupations || [],
                events: c.events || [],
                imClients: c.imClients || [],
                sipAddresses: c.sipAddresses || [],
                externalIds: c.externalIds || [],
                userDefined: c.userDefined || [],
                fileAs: c.fileAs,
                locations: c.locations || [],
                calendarUrls: c.calendarUrls || [],
                clientData: c.clientData || [],
                miscKeywords: c.miscKeywords || [],
                _raw: c
            }));
        },

        buildTable() {
            const self = this;
            const el = document.getElementById('contacts-table');
            if (!el) return;

            const columns = [
                {
                    formatter: "rowSelection",
                    titleFormatter: "rowSelection",
                    hozAlign: "center",
                    headerSort: false,
                    width: 40,
                    frozen: true
                }
            ];

            const colDefs = {
                firstName: {
                    title: t('columns.firstName'), field: 'firstName',
                    headerFilter: true, width: 140
                },
                lastName: {
                    title: t('columns.lastName'), field: 'lastName',
                    headerFilter: true, width: 140
                },
                phones: {
                    title: t('columns.phones'), field: 'phoneNumbers',
                    headerSort: false, width: 220,
                    formatter: (cell) => {
                        const phones = cell.getValue();
                        if (!phones || phones.length === 0) return '';
                        return phones.map(p =>
                            `<span class="phone-badge" title="${p.type || ''}">${p.value}</span>`
                        ).join('');
                    },
                    headerFilter: true,
                    headerFilterFunc: (hv, rv) => {
                        if (!hv) return true;
                        const s = hv.toLowerCase();
                        return (rv || []).some(p => (p.value || '').toLowerCase().includes(s));
                    }
                },
                emails: {
                    title: t('columns.emails'), field: 'emails',
                    headerSort: false, width: 220,
                    formatter: (cell) => {
                        const emails = cell.getValue();
                        if (!emails || emails.length === 0) return '';
                        return emails.map(e =>
                            `<span class="email-badge" title="${e.type || ''}">${e.value}</span>`
                        ).join('');
                    },
                    headerFilter: true,
                    headerFilterFunc: (hv, rv) => {
                        if (!hv) return true;
                        const s = hv.toLowerCase();
                        return (rv || []).some(e => (e.value || '').toLowerCase().includes(s));
                    }
                },
                organization: {
                    title: t('columns.organization'), field: 'organization',
                    headerFilter: true, width: 160
                },
                jobTitle: {
                    title: t('columns.jobTitle'), field: 'jobTitle',
                    headerFilter: true, width: 140
                },
                addresses: {
                    title: t('columns.addresses'), field: 'addresses',
                    headerSort: false, width: 200,
                    formatter: (cell) => {
                        const addrs = cell.getValue();
                        if (!addrs || addrs.length === 0) return '';
                        return addrs.map(a => a.formattedValue || [a.streetAddress, a.city, a.country].filter(Boolean).join(', ')).join('; ');
                    }
                },
                birthday: {
                    title: t('columns.birthday'), field: 'birthday',
                    headerFilter: true, width: 120
                },
                notes: {
                    title: t('columns.notes'), field: 'notes',
                    headerFilter: true, width: 200,
                    formatter: (cell) => {
                        const val = cell.getValue();
                        if (!val) return '';
                        return val.length > 80 ? val.substring(0, 80) + '...' : val;
                    }
                },
                labels: {
                    title: t('columns.labels'), field: 'labels',
                    headerSort: false, width: 200,
                    formatter: (cell) => {
                        const labels = cell.getValue();
                        if (!labels || labels.length === 0) return '';
                        return labels.map(l => `<span class="label-badge">${l.name}</span>`).join('');
                    }
                },
                nickname: {
                    title: t('columns.nickname'), field: 'nickname',
                    headerFilter: true, width: 120
                },
                urls: {
                    title: t('columns.urls'), field: 'urls',
                    headerSort: false, width: 200,
                    formatter: (cell) => {
                        const urls = cell.getValue();
                        if (!urls || urls.length === 0) return '';
                        return urls.map(u => u.value || u).join(', ');
                    }
                },
                relations: {
                    title: t('columns.relations'), field: 'relations',
                    headerSort: false, width: 160,
                    formatter: (cell) => {
                        const rels = cell.getValue();
                        if (!rels || rels.length === 0) return '';
                        return rels.map(r => r.person ? `${r.person} (${r.type || ''})` : r).join(', ');
                    }
                },
                middleName: {
                    title: t('columns.middleName'), field: 'middleName',
                    headerFilter: true, width: 130
                },
                honorificPrefix: {
                    title: t('columns.honorificPrefix'), field: 'honorificPrefix',
                    headerFilter: true, width: 100
                },
                honorificSuffix: {
                    title: t('columns.honorificSuffix'), field: 'honorificSuffix',
                    headerFilter: true, width: 100
                },
                gender: {
                    title: t('columns.gender'), field: 'gender',
                    headerFilter: true, width: 100
                },
                occupations: {
                    title: t('columns.occupations'), field: 'occupations',
                    headerSort: false, width: 160,
                    formatter: (cell) => {
                        const vals = cell.getValue();
                        if (!vals || vals.length === 0) return '';
                        return vals.join(', ');
                    }
                },
                events: {
                    title: t('columns.events'), field: 'events',
                    headerSort: false, width: 160,
                    formatter: (cell) => {
                        const vals = cell.getValue();
                        if (!vals || vals.length === 0) return '';
                        return vals.map(e => `${e.date} (${e.type || ''})`).join(', ');
                    }
                },
                imClients: {
                    title: t('columns.imClients'), field: 'imClients',
                    headerSort: false, width: 160,
                    formatter: (cell) => {
                        const vals = cell.getValue();
                        if (!vals || vals.length === 0) return '';
                        return vals.map(im => `${im.username} (${im.protocol || ''})`).join(', ');
                    }
                },
                sipAddresses: {
                    title: t('columns.sipAddresses'), field: 'sipAddresses',
                    headerSort: false, width: 160,
                    formatter: (cell) => {
                        const vals = cell.getValue();
                        if (!vals || vals.length === 0) return '';
                        return vals.map(s => s.value).join(', ');
                    }
                },
                externalIds: {
                    title: t('columns.externalIds'), field: 'externalIds',
                    headerSort: false, width: 160,
                    formatter: (cell) => {
                        const vals = cell.getValue();
                        if (!vals || vals.length === 0) return '';
                        return vals.map(e => `${e.value} (${e.type || ''})`).join(', ');
                    }
                },
                userDefined: {
                    title: t('columns.userDefined'), field: 'userDefined',
                    headerSort: false, width: 180,
                    formatter: (cell) => {
                        const vals = cell.getValue();
                        if (!vals || vals.length === 0) return '';
                        return vals.map(u => `${u.key}: ${u.value}`).join(', ');
                    }
                },
                fileAs: {
                    title: t('columns.fileAs'), field: 'fileAs',
                    headerFilter: true, width: 130
                },
                locations: {
                    title: t('columns.locations'), field: 'locations',
                    headerSort: false, width: 160,
                    formatter: (cell) => {
                        const vals = cell.getValue();
                        if (!vals || vals.length === 0) return '';
                        return vals.map(l => l.value).join(', ');
                    }
                },
                calendarUrls: {
                    title: t('columns.calendarUrls'), field: 'calendarUrls',
                    headerSort: false, width: 160,
                    formatter: (cell) => {
                        const vals = cell.getValue();
                        if (!vals || vals.length === 0) return '';
                        return vals.map(c => c.url).join(', ');
                    }
                },
                clientData: {
                    title: t('columns.clientData'), field: 'clientData',
                    headerSort: false, width: 180,
                    formatter: (cell) => {
                        const vals = cell.getValue();
                        if (!vals || vals.length === 0) return '';
                        return vals.map(c => `${c.key}: ${c.value}`).join(', ');
                    }
                },
                miscKeywords: {
                    title: t('columns.miscKeywords'), field: 'miscKeywords',
                    headerSort: false, width: 160,
                    formatter: (cell) => {
                        const vals = cell.getValue();
                        if (!vals || vals.length === 0) return '';
                        return vals.map(m => m.value).join(', ');
                    }
                }
            };

            for (const key of this.visibleColumns) {
                if (colDefs[key]) {
                    const col = { ...colDefs[key] };
                    col.cellClick = (e, cell) => {
                        const raw = cell.getRow().getData()._raw;
                        if (raw) self.openEditPanel(raw);
                    };
                    columns.push(col);
                }
            }

            // Action column
            columns.push({
                title: '', field: 'resourceName', width: 50,
                hozAlign: 'center', headerSort: false,
                formatter: () => `<button class="btn btn-sm btn-outline-danger p-0 px-1"><i class="bi bi-trash"></i></button>`,
                cellClick: (e, cell) => {
                    if (e.target.closest('.btn-outline-danger')) {
                        self.deleteContact(cell.getData());
                    }
                }
            });

            if (this.table) this.table.destroy();

            this.table = new Tabulator('#contacts-table', {
                layout: 'fitColumns',
                responsiveLayout: 'hide',
                pagination: true,
                paginationSize: 50,
                paginationSizeSelector: [25, 50, 100, 250, 500],
                movableColumns: true,
                selectable: true,
                selectableRangeMode: 'click',
                placeholder: t('contacts.noData'),
                data: this.getTableData(),
                columns: columns
            });

            // Tabulator event — must use Alpine-aware reference
            this.table.on('rowSelectionChanged', (data) => {
                // Force Alpine reactivity by splicing the array
                self.selectedContacts.splice(0, self.selectedContacts.length, ...data.map(r => r._raw || r));
            });
        },

        // --- Column Toggle ---
        toggleColumn(key) {
            const idx = this.visibleColumns.indexOf(key);
            if (idx >= 0) this.visibleColumns.splice(idx, 1);
            else this.visibleColumns.push(key);
            this.savePreferences();
            this.buildTable();
            if (this.contacts.length > 0) this.table.setData(this.getTableData());
        },

        // --- Filters ---
        applyFilter(filterType) {
            this.activeFilter = filterType === 'all' ? null : filterType;

            if (!filterType || filterType === 'all') {
                this.filteredContacts = [...this.contacts];
            } else if (filterType === 'multiPhone') {
                this.filteredContacts = this.contacts.filter(c => c.phoneNumbers && c.phoneNumbers.length > 1);
            } else if (filterType === 'noLabel') {
                this.filteredContacts = this.contacts.filter(c => !c.labels || c.labels.length === 0);
            } else if (filterType === 'byLabel') {
                if (this.selectedFilterLabels.length === 0) {
                    this.filteredContacts = [...this.contacts];
                } else {
                    this.filteredContacts = this.contacts.filter(c =>
                        c.labels && c.labels.some(l => this.selectedFilterLabels.includes(l.resourceName)));
                }
            } else if (filterType === 'duplicateNames') {
                const nameCount = {};
                this.contacts.forEach(c => {
                    const name = c.displayName?.toLowerCase()?.trim() || '';
                    if (name) nameCount[name] = (nameCount[name] || 0) + 1;
                });
                this.filteredContacts = this.contacts.filter(c => {
                    const name = c.displayName?.toLowerCase()?.trim() || '';
                    return name && nameCount[name] > 1;
                });
            } else if (filterType === 'noEmail') {
                this.filteredContacts = this.contacts.filter(c => !c.emails || c.emails.length === 0);
            } else if (filterType === 'noPhone') {
                this.filteredContacts = this.contacts.filter(c => !c.phoneNumbers || c.phoneNumbers.length === 0);
            } else if (filterType === 'incompleteName') {
                this.filteredContacts = this.contacts.filter(c => !c.firstName || !c.lastName);
            } else if (filterType === 'noOrganization') {
                this.filteredContacts = this.contacts.filter(c => !c.organization);
            } else if (filterType === 'hasNotes') {
                this.filteredContacts = this.contacts.filter(c => c.notes && c.notes.trim().length > 0);
            } else if (filterType === 'multiEmail') {
                this.filteredContacts = this.contacts.filter(c => c.emails && c.emails.length > 1);
            } else if (filterType === 'hasAddress') {
                this.filteredContacts = this.contacts.filter(c => c.addresses && c.addresses.length > 0);
            } else if (filterType === 'noAddress') {
                this.filteredContacts = this.contacts.filter(c => !c.addresses || c.addresses.length === 0);
            } else if (filterType === 'hasBirthday') {
                this.filteredContacts = this.contacts.filter(c => c.birthday && c.birthday.trim().length > 0);
            } else if (filterType === 'noBirthday') {
                this.filteredContacts = this.contacts.filter(c => !c.birthday || c.birthday.trim().length === 0);
            } else if (filterType === 'dirtyPhone') {
                this.filteredContacts = this.contacts.filter(c =>
                    c.phoneNumbers && c.phoneNumbers.some(p => /[^\d\s+]/.test(p.value)));
            } else if (filterType === 'byPhoneType') {
                if (this.phoneTypeFilter) {
                    this.filteredContacts = this.contacts.filter(c =>
                        c.phoneNumbers && c.phoneNumbers.some(p => p.type === this.phoneTypeFilter));
                } else {
                    this.filteredContacts = [...this.contacts];
                }
            } else if (filterType === 'phoneStartsWith') {
                const prefix = this.phoneStartsWith.trim();
                if (prefix) {
                    this.filteredContacts = this.contacts.filter(c =>
                        c.phoneNumbers && c.phoneNumbers.some(p => p.value.replace(/\s/g, '').startsWith(prefix)));
                } else {
                    this.filteredContacts = [...this.contacts];
                }
            } else if (filterType === 'phoneEndsWith') {
                const suffix = this.phoneEndsWith.trim();
                if (suffix) {
                    this.filteredContacts = this.contacts.filter(c =>
                        c.phoneNumbers && c.phoneNumbers.some(p => p.value.replace(/\s/g, '').endsWith(suffix)));
                } else {
                    this.filteredContacts = [...this.contacts];
                }
            } else if (filterType === 'phoneLength') {
                const len = parseInt(this.phoneLengthFilter);
                if (len > 0) {
                    this.filteredContacts = this.contacts.filter(c =>
                        c.phoneNumbers && c.phoneNumbers.some(p => p.value.replace(/[^\d]/g, '').length === len));
                } else {
                    this.filteredContacts = [...this.contacts];
                }
            } else if (filterType === 'hasMiddleName') {
                this.filteredContacts = this.contacts.filter(c => c.middleName && c.middleName.trim().length > 0);
            } else if (filterType === 'hasGender') {
                this.filteredContacts = this.contacts.filter(c => c.gender && c.gender.trim().length > 0);
            } else if (filterType === 'hasEvents') {
                this.filteredContacts = this.contacts.filter(c => c.events && c.events.length > 0);
            } else if (filterType === 'hasOccupation') {
                this.filteredContacts = this.contacts.filter(c => c.occupations && c.occupations.length > 0);
            } else if (filterType === 'hasUserDefined') {
                this.filteredContacts = this.contacts.filter(c => c.userDefined && c.userDefined.length > 0);
            } else if (filterType === 'hasImClients') {
                this.filteredContacts = this.contacts.filter(c => c.imClients && c.imClients.length > 0);
            } else if (filterType === 'hasExternalIds') {
                this.filteredContacts = this.contacts.filter(c => c.externalIds && c.externalIds.length > 0);
            }

            this.filteredCount = this.filteredContacts.length;
            if (this.table) this.table.setData(this.getTableData());
        },

        toggleFilterLabel(resourceName) {
            const idx = this.selectedFilterLabels.indexOf(resourceName);
            if (idx >= 0) this.selectedFilterLabels.splice(idx, 1);
            else this.selectedFilterLabels.push(resourceName);
        },

        // --- Contact Actions ---
        async deleteContact(rowData) {
            if (!confirm(t('confirm.delete'))) return;
            try {
                const rn = rowData.resourceName.replace('people/', '');
                await apiFetch(`/api/contacts/${rn}`, { method: 'DELETE' });
                showToast(t('toast.deleted'), 'success');
                // Remove from local cache too
                this.contacts = this.contacts.filter(c => c.resourceName !== rowData.resourceName);
                this.applyFilter(this.activeFilter || 'all');
            } catch { /* error shown */ }
        },

        // --- Edit Panel ---
        openEditPanel(contact) {
            this.editContact = contact;
            this.editPanelOpen = true;
            this.editForm = {
                firstName: contact.firstName || '',
                middleName: contact.middleName || '',
                lastName: contact.lastName || '',
                honorificPrefix: contact.honorificPrefix || '',
                honorificSuffix: contact.honorificSuffix || '',
                phoneNumbers: (contact.phoneNumbers || []).map(p => ({ value: p.value, type: p.type || 'mobile' })),
                emails: (contact.emails || []).map(e => ({ value: e.value, type: e.type || 'home' })),
                addresses: (contact.addresses || []).map(a => ({
                    type: a.type || 'home',
                    streetAddress: a.streetAddress || '',
                    city: a.city || '',
                    region: a.region || '',
                    postalCode: a.postalCode || '',
                    country: a.country || '',
                    countryCode: a.countryCode || ''
                })),
                organization: contact.organization || '',
                jobTitle: contact.jobTitle || '',
                notes: contact.notes || '',
                birthday: contact.birthday || '',
                nickname: contact.nickname || '',
                urls: (contact.urls || []).map(u => ({ value: u.value || u, type: u.type || 'other' })),
                relations: (contact.relations || []).map(r => ({ person: r.person || r, type: r.type || 'other' })),
                gender: contact.gender || '',
                occupations: (contact.occupations || []).map(o => ({ value: o })),
                events: (contact.events || []).map(e => ({ date: e.date || '', type: e.type || 'other' })),
                imClients: (contact.imClients || []).map(im => ({ username: im.username || '', protocol: im.protocol || '', type: im.type || 'other' })),
                sipAddresses: (contact.sipAddresses || []).map(s => ({ value: s.value || '', type: s.type || 'other' })),
                externalIds: (contact.externalIds || []).map(e => ({ value: e.value || '', type: e.type || 'other' })),
                userDefined: (contact.userDefined || []).map(u => ({ key: u.key || '', value: u.value || '' })),
                fileAs: contact.fileAs || '',
                locations: (contact.locations || []).map(l => ({ value: l.value || '', type: l.type || 'other' })),
                calendarUrls: (contact.calendarUrls || []).map(c => ({ url: c.url || '', type: c.type || 'other' })),
                clientData: (contact.clientData || []).map(c => ({ key: c.key || '', value: c.value || '' })),
                miscKeywords: (contact.miscKeywords || []).map(m => ({ value: m.value || '', type: m.type || 'other' })),
                labelsToAdd: [],
                labelsToRemove: []
            };
            // Ensure at least one row for easy adding
            if (this.editForm.phoneNumbers.length === 0)
                this.editForm.phoneNumbers.push({ value: '', type: 'mobile' });
            if (this.editForm.emails.length === 0)
                this.editForm.emails.push({ value: '', type: 'home' });
        },

        closeEditPanel() {
            this.editPanelOpen = false;
            this.editContact = null;
        },

        async saveEditContact() {
            if (!this.editContact) return;
            this.editSaving = true;
            try {
                const phones = this.editForm.phoneNumbers.filter(p => p.value.trim());
                const emails = this.editForm.emails.filter(e => e.value.trim());
                const addresses = this.editForm.addresses.filter(a =>
                    a.streetAddress.trim() || a.city.trim() || a.country.trim());
                const urls = this.editForm.urls.filter(u => u.value.trim());
                const relations = this.editForm.relations.filter(r => r.person.trim());

                const occupations = this.editForm.occupations.filter(o => o.value.trim()).map(o => o.value);
                const events = this.editForm.events.filter(e => e.date.trim());
                const imClients = this.editForm.imClients.filter(im => im.username.trim());
                const sipAddrs = this.editForm.sipAddresses.filter(s => s.value.trim());
                const extIds = this.editForm.externalIds.filter(e => e.value.trim());
                const userDef = this.editForm.userDefined.filter(u => u.key.trim() || u.value.trim());
                const locs = this.editForm.locations.filter(l => l.value.trim());
                const calUrls = this.editForm.calendarUrls.filter(c => c.url.trim());
                const cliData = this.editForm.clientData.filter(c => c.key.trim() || c.value.trim());
                const miscKw = this.editForm.miscKeywords.filter(m => m.value.trim());

                await apiFetch('/api/contacts', {
                    method: 'PUT',
                    body: JSON.stringify({
                        resourceName: this.editContact.resourceName,
                        etag: this.editContact.etag,
                        firstName: this.editForm.firstName,
                        middleName: this.editForm.middleName || null,
                        lastName: this.editForm.lastName,
                        honorificPrefix: this.editForm.honorificPrefix || null,
                        honorificSuffix: this.editForm.honorificSuffix || null,
                        phoneNumbers: phones,
                        emails: emails,
                        addresses: addresses,
                        organization: this.editForm.organization || null,
                        jobTitle: this.editForm.jobTitle || null,
                        notes: this.editForm.notes || null,
                        birthday: this.editForm.birthday || null,
                        nickname: this.editForm.nickname || null,
                        urls: urls.length > 0 ? urls : null,
                        relations: relations.length > 0 ? relations : null,
                        gender: this.editForm.gender || null,
                        occupations: occupations.length > 0 ? occupations : null,
                        events: events.length > 0 ? events : null,
                        imClients: imClients.length > 0 ? imClients : null,
                        sipAddresses: sipAddrs.length > 0 ? sipAddrs : null,
                        externalIds: extIds.length > 0 ? extIds : null,
                        userDefined: userDef.length > 0 ? userDef : null,
                        fileAs: this.editForm.fileAs || null,
                        locations: locs.length > 0 ? locs : null,
                        calendarUrls: calUrls.length > 0 ? calUrls : null,
                        clientData: cliData.length > 0 ? cliData : null,
                        miscKeywords: miscKw.length > 0 ? miscKw : null
                    })
                });

                // Handle label changes in edit panel
                const rn = this.editContact.resourceName;
                if (this.editForm.labelsToAdd.length > 0) {
                    await apiFetch('/api/contacts/batch-label', {
                        method: 'POST',
                        body: JSON.stringify({
                            contactResourceNames: [rn],
                            labelsToAdd: this.editForm.labelsToAdd,
                            labelsToRemove: null
                        })
                    });
                }
                if (this.editForm.labelsToRemove.length > 0) {
                    await apiFetch('/api/contacts/batch-label', {
                        method: 'POST',
                        body: JSON.stringify({
                            contactResourceNames: [rn],
                            labelsToAdd: null,
                            labelsToRemove: this.editForm.labelsToRemove
                        })
                    });
                }

                showToast(t('edit.saved'), 'success');
                // Fetch only the updated contact from Google (not all)
                await this.refreshSingleContact(rn);
            } catch { /* error shown by apiFetch */ }
            this.editSaving = false;
        },

        async deleteEditContact() {
            if (!this.editContact) return;
            await this.deleteContact(this.editContact);
            this.closeEditPanel();
        },

        // Edit panel label helpers
        editContactHasLabel(labelRn) {
            if (!this.editContact?.labels) return false;
            const has = this.editContact.labels.some(l => l.resourceName === labelRn);
            // Check pending changes
            if (this.editForm.labelsToAdd.includes(labelRn)) return true;
            if (this.editForm.labelsToRemove.includes(labelRn)) return false;
            return has;
        },

        toggleEditLabel(labelRn) {
            const currentlyHas = this.editContact?.labels?.some(l => l.resourceName === labelRn) || false;

            if (currentlyHas) {
                // Toggle remove
                const ri = this.editForm.labelsToRemove.indexOf(labelRn);
                if (ri >= 0) this.editForm.labelsToRemove.splice(ri, 1);
                else this.editForm.labelsToRemove.push(labelRn);
                // Clean conflicting add
                const ai = this.editForm.labelsToAdd.indexOf(labelRn);
                if (ai >= 0) this.editForm.labelsToAdd.splice(ai, 1);
            } else {
                // Toggle add
                const ai = this.editForm.labelsToAdd.indexOf(labelRn);
                if (ai >= 0) this.editForm.labelsToAdd.splice(ai, 1);
                else this.editForm.labelsToAdd.push(labelRn);
                // Clean conflicting remove
                const ri = this.editForm.labelsToRemove.indexOf(labelRn);
                if (ri >= 0) this.editForm.labelsToRemove.splice(ri, 1);
            }
        },

        // --- Label Modal ---
        openLabelModal() {
            this.labelModalTab = 'add';
            this.labelsToAdd = [];
            this.labelsToRemove = [];
            this.newLabelName = '';
            new bootstrap.Modal(document.getElementById('labelModal')).show();
        },

        toggleLabelSelection(resourceName) {
            const arr = this.labelModalTab === 'add' ? this.labelsToAdd : this.labelsToRemove;
            const idx = arr.indexOf(resourceName);
            if (idx >= 0) arr.splice(idx, 1);
            else arr.push(resourceName);
        },

        async createAndSelectLabel() {
            if (!this.newLabelName.trim()) return;
            try {
                const label = await apiFetch('/api/labels', {
                    method: 'POST',
                    body: JSON.stringify({ name: this.newLabelName.trim() })
                });
                this.labels.push(label);
                this.labelsToAdd.push(label.resourceName);
                this.newLabelName = '';
            } catch { /* error shown */ }
        },

        async applyLabelChanges() {
            this.labelProcessing = true;
            const contactRns = this.selectedContacts.map(c => c.resourceName);
            this.startProgressMonitor();
            try {
                await apiFetch('/api/contacts/batch-label', {
                    method: 'POST',
                    body: JSON.stringify({
                        contactResourceNames: contactRns,
                        labelsToAdd: this.labelsToAdd.length > 0 ? this.labelsToAdd : null,
                        labelsToRemove: this.labelsToRemove.length > 0 ? this.labelsToRemove : null
                    })
                });
                showToast(t('toast.labelsUpdated'), 'success');
                bootstrap.Modal.getInstance(document.getElementById('labelModal'))?.hide();
                await this.fetchContacts();
            } catch { /* error shown */ }
            this.labelProcessing = false;
            this.stopProgressMonitor();
        },

        // --- Split Modal ---
        openSplitModal() {
            this.splitOptions = {
                copyFields: true, keepLabels: true,
                addExtraLabel: false, extraLabelRn: '', newLabelName: ''
            };
            new bootstrap.Modal(document.getElementById('splitModal')).show();
        },

        async executeSplit() {
            this.splitProcessing = true;
            const multiPhoneContacts = this.selectedContacts
                .filter(c => c.phoneNumbers && c.phoneNumbers.length > 1);
            this.startProgressMonitor();
            try {
                const result = await apiFetch('/api/contacts/split', {
                    method: 'POST',
                    body: JSON.stringify({
                        resourceNames: multiPhoneContacts.map(c => c.resourceName),
                        copyOtherFields: this.splitOptions.copyFields,
                        keepSameLabels: this.splitOptions.keepLabels,
                        addExtraLabel: this.splitOptions.addExtraLabel,
                        extraLabelResourceName: this.splitOptions.extraLabelRn || null,
                        newLabelName: this.splitOptions.newLabelName || null
                    })
                });

                showToast(t('split.result', {
                    created: result.newContactsCreated,
                    original: result.originalCount
                }), 'success');

                bootstrap.Modal.getInstance(document.getElementById('splitModal'))?.hide();
                await this.fetchContacts();
            } catch { /* error shown */ }
            this.splitProcessing = false;
            this.stopProgressMonitor();
        },

        // --- Export Modal ---
        openExportModal() {
            this.exportOptions.fields = [...this.visibleColumns];
            new bootstrap.Modal(document.getElementById('exportModal')).show();
        },

        toggleExportField(key) {
            const idx = this.exportOptions.fields.indexOf(key);
            if (idx >= 0) this.exportOptions.fields.splice(idx, 1);
            else this.exportOptions.fields.push(key);
        },

        async executeExport() {
            this.exporting = true;
            try {
                // Get filtered contact resource names if a filter is active
                let contactRns = null;
                if (this.activeFilter) {
                    contactRns = this.filteredContacts.map(c => c.resourceName);
                }

                const res = await fetch('/api/export', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({
                        format: this.exportOptions.format,
                        fields: this.exportOptions.fields,
                        includeHeader: this.exportOptions.includeHeader,
                        extraPadding: this.exportOptions.extraPadding,
                        contactResourceNames: contactRns
                    })
                });

                if (!res.ok) {
                    const text = await res.text();
                    showToast(text || 'Export failed', 'danger');
                    this.exporting = false;
                    return;
                }

                const blob = await res.blob();
                const filename = this.exportOptions.format === 'csv' ? 'contacts.csv' : 'contacts.txt';
                const url = URL.createObjectURL(blob);
                const a = document.createElement('a');
                a.href = url;
                a.download = filename;
                a.click();
                URL.revokeObjectURL(url);

                showToast(t('toast.exportReady'), 'success');
                bootstrap.Modal.getInstance(document.getElementById('exportModal'))?.hide();
            } catch (err) {
                showToast('Export failed: ' + (err.message || ''), 'danger');
            }
            this.exporting = false;
        },

        // --- Single Contact Refresh ---
        async refreshSingleContact(resourceName) {
            try {
                const rn = resourceName.replace('people/', '');
                const updated = await apiFetch(`/api/contacts/${rn}`);
                if (updated) {
                    // Replace in local array
                    const idx = this.contacts.findIndex(c => c.resourceName === resourceName);
                    if (idx >= 0) {
                        this.contacts[idx] = updated;
                    } else {
                        this.contacts.push(updated);
                    }
                    this.applyFilter(this.activeFilter || 'all');
                    this.openEditPanel(updated);
                } else {
                    this.closeEditPanel();
                }
            } catch {
                // Fallback: close panel
                this.closeEditPanel();
            }
        },

        // --- Phone Types ---
        scanPhoneTypes() {
            const typeMap = {};
            for (const c of this.contacts) {
                for (const p of (c.phoneNumbers || [])) {
                    const t = p.type || '(empty)';
                    typeMap[t] = (typeMap[t] || 0) + 1;
                }
            }
            this.allPhoneTypes = Object.entries(typeMap)
                .map(([type, count]) => ({ type, count }))
                .sort((a, b) => b.count - a.count);
        },

        openPhoneTypeModal() {
            this.phoneTypeNewType = 'mobile';
            this.phoneTypeCustomType = '';
            new bootstrap.Modal(document.getElementById('phoneTypeModal')).show();
        },

        getEffectivePhoneType() {
            return this.phoneTypeNewType === '_custom' ? this.phoneTypeCustomType.trim() : this.phoneTypeNewType;
        },

        async executePhoneTypeChange() {
            const targetType = this.phoneTypeFilter;
            const newType = this.getEffectivePhoneType();
            if (!targetType || !newType) return;
            const contactsToUpdate = this.selectedContacts.filter(c =>
                c.phoneNumbers && c.phoneNumbers.some(p => p.type === targetType));
            if (contactsToUpdate.length === 0) return;

            this.phoneTypeProcessing = true;
            this.startProgressMonitor();

            try {
                const result = await apiFetch('/api/contacts/change-phone-type', {
                    method: 'POST',
                    body: JSON.stringify({
                        resourceNames: contactsToUpdate.map(c => c.resourceName),
                        fromType: targetType,
                        toType: newType
                    })
                });

                this.stopProgressMonitor();
                showToast(t('phoneType.result', { count: result.updatedCount }), 'success');
                bootstrap.Modal.getInstance(document.getElementById('phoneTypeModal'))?.hide();
                await this.fetchContacts();
            } catch { /* error shown */ }
            this.phoneTypeProcessing = false;
            this.stopProgressMonitor();
        },

        // --- Phone Prefix Modal ---
        openPhonePrefixModal() {
            this.phonePrefixMode = 'ifMissing';
            this.phonePrefixValue = '';
            new bootstrap.Modal(document.getElementById('phonePrefixModal')).show();
        },

        async executePhonePrefix() {
            const prefix = this.phonePrefixValue.trim();
            if (!prefix) return;
            const contactRns = this.selectedContacts
                .filter(c => c.phoneNumbers && c.phoneNumbers.length > 0)
                .map(c => c.resourceName);
            if (contactRns.length === 0) return;

            this.phonePrefixProcessing = true;
            this.startProgressMonitor();

            try {
                const result = await apiFetch('/api/contacts/add-phone-prefix', {
                    method: 'POST',
                    body: JSON.stringify({
                        resourceNames: contactRns,
                        prefix: prefix,
                        onlyIfMissing: this.phonePrefixMode === 'ifMissing'
                    })
                });

                this.stopProgressMonitor();
                showToast(t('phonePrefix.result', { count: result.updatedCount }), 'success');
                bootstrap.Modal.getInstance(document.getElementById('phonePrefixModal'))?.hide();
                await this.fetchContacts();
            } catch { /* error shown */ }
            this.phonePrefixProcessing = false;
            this.stopProgressMonitor();
        },

        // --- Find & Replace Modal ---
        openFindReplaceModal() {
            this.findReplace = { field: 'phone', find: '', replace: '', caseSensitive: false, wholeField: false };
            new bootstrap.Modal(document.getElementById('findReplaceModal')).show();
        },

        async executeFindReplace() {
            if (!this.findReplace.find.trim()) return;
            const contactRns = this.selectedContacts.map(c => c.resourceName);
            if (contactRns.length === 0) return;

            this.findReplaceProcessing = true;
            this.startProgressMonitor();
            try {
                const result = await apiFetch('/api/contacts/find-replace', {
                    method: 'POST',
                    body: JSON.stringify({
                        resourceNames: contactRns,
                        field: this.findReplace.field,
                        find: this.findReplace.find,
                        replace: this.findReplace.replace,
                        caseSensitive: this.findReplace.caseSensitive,
                        wholeField: this.findReplace.wholeField
                    })
                });

                this.stopProgressMonitor();
                showToast(t('findReplace.result', {
                    contacts: result.contactsUpdated,
                    replacements: result.replacementsMade
                }), 'success');
                bootstrap.Modal.getInstance(document.getElementById('findReplaceModal'))?.hide();
                await this.fetchContacts();
            } catch { /* error shown */ }
            this.findReplaceProcessing = false;
            this.stopProgressMonitor();
        },

        // --- Bulk Progress SSE ---
        startProgressMonitor() {
            this.bulkProgress = { current: 0, total: 0, currentName: t('bulk.processing') };
            if (this._progressSource) this._progressSource.close();
            this._progressSource = new EventSource('/api/contacts/progress');
            this._progressSource.onmessage = (e) => {
                try {
                    const data = JSON.parse(e.data);
                    if (data && data.Total > 0) {
                        this.bulkProgress = {
                            current: data.Current,
                            total: data.Total,
                            currentName: data.CurrentName || ''
                        };
                    }
                } catch { /* ignore parse errors */ }
            };
        },

        stopProgressMonitor() {
            if (this._progressSource) {
                this._progressSource.close();
                this._progressSource = null;
            }
            this.bulkProgress = null;
        },

        // --- Phone Clean Modal ---
        openPhoneCleanModal() {
            // Scan selected contacts to find all non-standard chars in phone numbers
            const charSet = new Set();
            let hasSpaces = false;
            for (const c of this.selectedContacts) {
                for (const p of (c.phoneNumbers || [])) {
                    for (const ch of p.value) {
                        if (/\s/.test(ch)) { hasSpaces = true; }
                        else if (!/[\d+]/.test(ch)) { charSet.add(ch); }
                    }
                }
            }
            this.phoneCleanChars = [];
            // Add space as first option (unchecked by default)
            if (hasSpaces) {
                this.phoneCleanChars.push({ char: ' ', label: t('phoneClean.space'), checked: false });
            }
            // Add other non-standard chars (checked by default)
            const others = Array.from(charSet).sort().map(ch => ({
                char: ch,
                label: ch === '-' ? 'Dash (-)' : ch === '(' ? 'Paren (' : ch === ')' ? 'Paren )' :
                       ch === '.' ? 'Dot (.)' : ch === '/' ? 'Slash (/)' : `"${ch}"`,
                checked: true
            }));
            this.phoneCleanChars.push(...others);

            if (this.phoneCleanChars.length === 0) {
                showToast(t('phoneClean.noChars'), 'info');
                return;
            }
            new bootstrap.Modal(document.getElementById('phoneCleanModal')).show();
        },

        async executePhoneClean() {
            const charsToRemove = this.phoneCleanChars.filter(c => c.checked).map(c => c.char);
            if (charsToRemove.length === 0) return;

            this.phoneCleanProcessing = true;
            const contactRns = this.selectedContacts
                .filter(c => c.phoneNumbers && c.phoneNumbers.some(p =>
                    charsToRemove.some(ch => p.value.includes(ch))))
                .map(c => c.resourceName);
            this.startProgressMonitor();
            try {
                const result = await apiFetch('/api/contacts/clean-phones', {
                    method: 'POST',
                    body: JSON.stringify({
                        resourceNames: contactRns,
                        charsToRemove: charsToRemove
                    })
                });

                showToast(t('phoneClean.result', { count: result.updatedCount }), 'success');
                bootstrap.Modal.getInstance(document.getElementById('phoneCleanModal'))?.hide();
                await this.fetchContacts();
            } catch { /* error shown */ }
            this.phoneCleanProcessing = false;
            this.stopProgressMonitor();
        },

        // --- Label Management Modal ---
        openLabelManageModal() {
            this.manageLabelNewName = '';
            new bootstrap.Modal(document.getElementById('labelManageModal')).show();
        },

        async createManagedLabel() {
            if (!this.manageLabelNewName?.trim()) return;
            try {
                const label = await apiFetch('/api/labels', {
                    method: 'POST',
                    body: JSON.stringify({ name: this.manageLabelNewName.trim() })
                });
                this.labels.push(label);
                this.manageLabelNewName = '';
                showToast(t('toast.labelCreated'), 'success');
            } catch { /* error shown */ }
        },

        async deleteManagedLabel(label) {
            if (!confirm(t('labels.confirmDelete', { name: label.name }))) return;
            try {
                await apiFetch(`/api/labels/${label.resourceName}`, { method: 'DELETE' });
                this.labels = this.labels.filter(l => l.resourceName !== label.resourceName);
                showToast(t('toast.labelDeleted'), 'success');
            } catch { /* error shown */ }
        },

        // --- Edit Panel: Create New Label ---
        async createEditLabel() {
            if (!this.editNewLabelName?.trim()) return;
            try {
                const label = await apiFetch('/api/labels', {
                    method: 'POST',
                    body: JSON.stringify({ name: this.editNewLabelName.trim() })
                });
                this.labels.push(label);
                // Auto-check the new label for this contact
                this.editForm.labelsToAdd.push(label.resourceName);
                this.editNewLabelName = '';
                showToast(t('toast.labelCreated'), 'success');
            } catch { /* error shown */ }
        },

        // --- Utility ---
        copyToClipboard(text) {
            navigator.clipboard.writeText(text).then(() => {
                showToast('Copied to clipboard', 'success');
            });
        }
    };
}
