// Saves a file produced in the app. Blazor passes a .NET byte[] as a Uint8Array.
window.downloadFile = function (filename, contentType, bytes) {
    const url = URL.createObjectURL(new Blob([bytes], { type: contentType }));
    const link = document.createElement('a');
    link.href = url;
    link.download = filename;
    document.body.appendChild(link);
    link.click();
    link.remove();
    setTimeout(() => URL.revokeObjectURL(url), 10000);
};

// Thumbnails of picked images: a browser URL for the bytes, released with revokeObjectUrl.
window.createObjectUrl = function (bytes, contentType) {
    return URL.createObjectURL(new Blob([bytes], { type: contentType }));
};

window.revokeObjectUrl = function (url) {
    URL.revokeObjectURL(url);
};

// Images to PDF: lets the browser's own (fast) image decoder turn an image into a JPEG
// a PDF can hold as it is: upright, on white instead of transparency, and at most
// maxPixels on the long side (0 = keep the size). Returns the JPEG's bytes.
window.imageToJpeg = async function (bytes, contentType, maxPixels, quality) {
    const bitmap = await createImageBitmap(new Blob([bytes], { type: contentType }));
    const scale = maxPixels > 0 ? Math.min(1, maxPixels / Math.max(bitmap.width, bitmap.height)) : 1;
    const canvas = document.createElement('canvas');
    canvas.width = Math.max(1, Math.round(bitmap.width * scale));
    canvas.height = Math.max(1, Math.round(bitmap.height * scale));
    const context = canvas.getContext('2d');
    context.fillStyle = '#ffffff';
    context.fillRect(0, 0, canvas.width, canvas.height);
    context.imageSmoothingQuality = 'high';
    context.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
    bitmap.close();
    const blob = await new Promise(resolve => canvas.toBlob(resolve, 'image/jpeg', quality));
    canvas.width = canvas.height = 0; // free the canvas memory right away (matters on phones)
    if (!blob) throw new Error('The browser could not convert this image.');
    return new Uint8Array(await blob.arrayBuffer());
};
