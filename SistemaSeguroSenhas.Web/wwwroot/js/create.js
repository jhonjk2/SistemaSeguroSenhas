document.getElementById('secretForm').addEventListener('submit', async (e) => {
    e.preventDefault();
    const btn = document.getElementById('btnSubmit');
    const errorMsg = document.getElementById('errorMsg');
    const resultBox = document.getElementById('resultBox');

    btn.disabled = true;
    btn.textContent = 'A encriptar...';
    errorMsg.style.display = 'none';

    const accessPasswordValue = document.getElementById('accessPassword').value.trim();

    const payload = {
        plainTextPassword: document.getElementById('password').value,
        recipientEmail: document.getElementById('email').value,
        expirationHours: parseInt(document.getElementById('expiration').value),
        accessPassword: accessPasswordValue ? accessPasswordValue : null
    };

    try {
        const response = await fetch('/api/Secrets', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });

        const data = await response.json();
        if (!response.ok) throw new Error(data.message || 'Erro ao criar segredo.');

        document.getElementById('qrImage').src = data.qrCodeBase64;
        document.getElementById('shareUrlInput').value = data.shareUrl;
        resultBox.style.display = 'block';

        document.getElementById('password').value = '';
        document.getElementById('accessPassword').value = '';
    } catch (err) {
        errorMsg.textContent = err.message;
        errorMsg.style.display = 'block';
    } finally {
        btn.disabled = false;
        btn.textContent = 'Gerar Link Seguro e QR Code';
    }
});

document.getElementById('btnCopy').addEventListener('click', () => {
    const input = document.getElementById('shareUrlInput');
    input.select();
    navigator.clipboard.writeText(input.value);
    alert('Link copiado para a área de transferência!');
});