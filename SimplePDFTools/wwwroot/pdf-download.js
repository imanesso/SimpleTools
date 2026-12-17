// Triggers a browser download for a file the server produced (base64-encoded).
window.downloadFromBytes = function (filename, base64) {
    const link = document.createElement('a');
    link.href = 'data:application/octet-stream;base64,' + base64;
    link.download = filename;
    document.body.appendChild(link);
    link.click();
    link.remove();
};
