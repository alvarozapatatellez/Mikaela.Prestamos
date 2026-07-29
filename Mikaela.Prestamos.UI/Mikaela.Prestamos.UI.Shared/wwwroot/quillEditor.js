window.quillEditor = {
    instances: {},

    init: function (id, dotNetRef, toolbarOptions, placeholder) {
        if (this.instances[id]) {
            this.instances[id].quill.root.innerHTML = '';
            this.destroy(id);
        }

        var toolbar = toolbarOptions || [
            [{ 'header': [1, 2, 3, false] }],
            ['bold', 'italic', 'underline', 'strike'],
            [{ 'list': 'ordered' }, { 'list': 'bullet' }],
            [{ 'align': [] }],
            ['clean']
        ];

        var quill = new Quill('#' + id, {
            modules: {
                toolbar: toolbar
            },
            placeholder: placeholder || 'Escriba el contenido de la plantilla...',
            theme: 'snow'
        });

        quill.on('text-change', function () {
            var html = quill.root.innerHTML;
            if (html === '<p><br></p>') html = '';
            if (dotNetRef) {
                dotNetRef.invokeMethodAsync('OnContentChanged', html);
            }
        });

        this.instances[id] = {
            quill: quill,
            dotNetRef: dotNetRef
        };
    },

    setContent: function (id, html) {
        var inst = this.instances[id];
        if (!inst) return;
        if (!html || html === '<p><br></p>') {
            inst.quill.root.innerHTML = '';
        } else {
            inst.quill.root.innerHTML = html;
        }
    },

    getContent: function (id) {
        var inst = this.instances[id];
        if (!inst) return '';
        var html = inst.quill.root.innerHTML;
        return html === '<p><br></p>' ? '' : html;
    },

    insertPlaceholder: function (id, placeholder) {
        var inst = this.instances[id];
        if (!inst) return;
        var range = inst.quill.getSelection(true);
        inst.quill.insertText(range.index, placeholder);
        inst.quill.setSelection(range.index + placeholder.length);
    },

    destroy: function (id) {
        var inst = this.instances[id];
        if (inst) {
            if (inst.quill) {
                inst.quill.root.innerHTML = '';
            }
            delete this.instances[id];
        }
    }
};
