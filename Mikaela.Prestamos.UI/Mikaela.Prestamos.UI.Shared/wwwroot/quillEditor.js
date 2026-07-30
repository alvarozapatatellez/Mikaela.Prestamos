export function initQuill(id, dotNetRef, placeholder) {
    var existing = document.getElementById(id);
    if (!existing) return false;

    if (window.quillEditor && window.quillEditor.instances && window.quillEditor.instances[id]) {
        window.quillEditor.instances[id].quill.root.innerHTML = '';
        delete window.quillEditor.instances[id];
    }

    var toolbar = [
        [{ 'header': [1, 2, 3, false] }],
        ['bold', 'italic', 'underline', 'strike'],
        [{ 'list': 'ordered' }, { 'list': 'bullet' }],
        [{ 'align': [] }],
        ['clean']
    ];

    var quill = new Quill('#' + id, {
        modules: { toolbar: toolbar },
        placeholder: placeholder || 'Escriba el contenido...',
        theme: 'snow'
    });

    quill.on('text-change', function () {
        var html = quill.root.innerHTML;
        if (html === '<p><br></p>') html = '';
        if (dotNetRef) {
            dotNetRef.invokeMethodAsync('OnContentChanged', html);
        }
    });

    if (!window.quillEditor) window.quillEditor = { instances: {} };
    if (!window.quillEditor.instances) window.quillEditor.instances = {};
    window.quillEditor.instances[id] = { quill: quill, dotNetRef: dotNetRef };
    return true;
}

export function setQuillContent(id, html) {
    var inst = window.quillEditor && window.quillEditor.instances ? window.quillEditor.instances[id] : null;
    if (!inst || !inst.quill) return;

    inst.quill.root.innerHTML = '';
    if (!html || html === '<p><br></p>') return;

    try {
        inst.quill.clipboard.dangerouslyPasteHTML(0, html);
    } catch {
        inst.quill.root.innerHTML = html;
    }
}

export function getQuillContent(id) {
    var inst = window.quillEditor && window.quillEditor.instances ? window.quillEditor.instances[id] : null;
    if (!inst || !inst.quill) return '';
    var html = inst.quill.root.innerHTML;
    return html === '<p><br></p>' ? '' : html;
}

export function insertQuillPlaceholder(id, placeholder) {
    var inst = window.quillEditor && window.quillEditor.instances ? window.quillEditor.instances[id] : null;
    if (!inst || !inst.quill) return;
    var range = inst.quill.getSelection(true);
    inst.quill.insertText(range.index, placeholder);
    inst.quill.setSelection(range.index + placeholder.length);
}

export function destroyQuill(id) {
    var inst = window.quillEditor && window.quillEditor.instances ? window.quillEditor.instances[id] : null;
    if (inst && inst.quill) {
        inst.quill.root.innerHTML = '';
    }
    if (window.quillEditor && window.quillEditor.instances) {
        delete window.quillEditor.instances[id];
    }
}
