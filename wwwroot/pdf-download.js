window.downloadFromBytes = function(filename, base64) {
    try {
        const link = document.createElement('a');
        link.href = 'data:application/octet-stream;base64,' + base64;
        link.download = filename;
        document.body.appendChild(link);
        link.click();
        link.remove();
        console.log('Download gestartet: ' + filename);
    } catch (err) {
        console.error('Download-Fehler:', err);
    }
};

console.log('downloadFromBytes verfügbar:', typeof window.downloadFromBytes === 'function');