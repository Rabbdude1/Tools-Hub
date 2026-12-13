const previewRenderers = [
    {
        match: (mime) => mime.startsWith('image/'),
        render: (url, file) => {
            const img = document.createElement('img');
            img.src = url;
            img.alt = file.fileName;
            img.className = 'preview-img';
            return img;
        }
    },
    {
        match: (mime) => mime === 'application/pdf' || mime === 'text/html',
        render: (url) => {
            const iframe = document.createElement('iframe');
            iframe.src = url;
            iframe.className = 'preview-frame';
            return iframe;
        }
    },
    {
        match: (mime) => mime.startsWith('audio/'),
        render: (url) => {
            const audio = document.createElement('audio');
            audio.src = url;
            audio.controls = true;
            return audio;
        }
    },
    {
        match: (mime) => mime.startsWith('video/'),
        render: (url) => {
            const video = document.createElement('video');
            video.src = url;
            video.controls = true;
            video.className = 'preview-img';
            return video;
        }
    },
    {
        match: (mime) => mime.startsWith('text/') || mime === 'application/json',
        render: (url) => {
            const pre = document.createElement('pre');
            pre.className = 'preview-text';
            fetch(url).then(r => r.text()).then(txt => { pre.textContent = txt; });
            return pre;
        }
    }
];

export function registerPreviewRenderer(matchFn, renderFn) {
    previewRenderers.unshift({ match: matchFn, render: renderFn });
}

export function renderFileOutput(file, container) {
    container.hidden = false;

    let downloadUrl = file.url;
    if (!downloadUrl && file.base64Data) {
        const byteChars = atob(file.base64Data);
        const byteNumbers = new Array(byteChars.length);
        for (let i = 0; i < byteChars.length; i++) {
            byteNumbers[i] = byteChars.charCodeAt(i);
        }
        const blob = new Blob([new Uint8Array(byteNumbers)], { type: file.mimeType || 'application/octet-stream' });
        downloadUrl = URL.createObjectURL(blob);
    }

    const downloadLink = document.createElement('a');
    downloadLink.href = downloadUrl;
    downloadLink.download = file.fileName || 'download';
    downloadLink.className = 'download-btn';
    downloadLink.textContent = `Download ${file.fileName || 'File'}`;
    container.appendChild(downloadLink);

    if (!file.preview) return;

    const mime = (file.mimeType || '').toLowerCase();
    const handler = previewRenderers.find(r => r.match(mime));
    if (handler) {
        container.appendChild(handler.render(downloadUrl, file));
    }
}
