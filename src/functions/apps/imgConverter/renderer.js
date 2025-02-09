document.addEventListener('DOMContentLoaded', () => {
    const form = document.getElementById('converter');
    const statusMessage = document.getElementById('status-message');
    let conversionStartTime;
    let timerInterval;

    function updateStatus(message, type) {
        statusMessage.textContent = message;
        statusMessage.className = '';
        statusMessage.classList.add(`status-${type}`);
    }

    function startTimer() {
        conversionStartTime = Date.now();
        timerInterval = setInterval(() => {
            const elapsed = Math.round((Date.now() - conversionStartTime) / 1000);
            updateStatus(`Convirtiendo imagen... (${elapsed}s)`, 'info');
        }, 1000);
    }

    function stopTimer() {
        clearInterval(timerInterval);
    }

    document.getElementById('fileInput').addEventListener('change', (e) => {
        const file = e.target.files[0];
        if (file) {
            updateStatus(`Imagen cargada: ${file.name}`, 'success');
        }
    });

    async function convertImage(file, format, width, height) {
        return new Promise((resolve, reject) => {
            const img = new Image();
            img.onload = () => {
                const finalWidth = width || img.width;
                const finalHeight = height || img.height;
                const canvas = document.createElement('canvas');
                canvas.width = finalWidth;
                canvas.height = finalHeight;
                const ctx = canvas.getContext('2d');
                ctx.drawImage(img, 0, 0, finalWidth, finalHeight);
                canvas.toBlob((blob) => {
                    resolve(blob);
                }, `image/${format}`);
            };
            img.onerror = reject;
            img.src = URL.createObjectURL(file);
        });
    }

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        
        const file = document.getElementById('fileInput').files[0];
        const format = document.getElementById('outputFormat').value;
        const width = parseInt(document.getElementById('outputWidth').value) || null;
        const height = parseInt(document.getElementById('outputHeight').value) || null;

        if (!file) {
            updateStatus('Por favor selecciona una imagen', 'error');
            return;
        }

        try {
            updateStatus('Iniciando conversión...', 'info');
            startTimer();
            
            const convertedBlob = await convertImage(file, format, width, height);
            
            stopTimer();
            
            const originalFileName = file.name;
            const newFileName = originalFileName.substring(0, originalFileName.lastIndexOf('.')) || originalFileName;
            
            const link = document.createElement('a');
            link.href = URL.createObjectURL(convertedBlob);
            link.download = `${newFileName}.${format}`;
            link.click();
            URL.revokeObjectURL(link.href);
            
            updateStatus('¡Conversión completada!', 'success');
        } catch (err) {
            stopTimer();
            updateStatus('Error durante la conversión', 'error');
            console.error(err);
        }
    });
});
