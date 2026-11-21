const urlParams = new URLSearchParams(window.location.search);
const tokenId = urlParams.get('token');
const errorMsg = document.getElementById('errorMsg');
const btnRequestOtp = document.getElementById('btnRequestOtp');
const btnReveal = document.getElementById('btnReveal');

let requiresAccessPassword = false;

if (!tokenId) {
    showError('Link inválido: identificador do token não encontrado.');
    btnRequestOtp.disabled = true;
}

function showError(msg) {
    errorMsg.textContent = msg;
    errorMsg.style.display = 'block';
}

async function parseResponseSafe(res) {
    const text = await res.text();
    if (!text) return {};
    try {
        return JSON.parse(text);
    } catch {
        return { message: `Erro inesperado do servidor (HTTP ${res.status}).` };
    }
}

btnRequestOtp.addEventListener('click', async () => {
    const email = document.getElementById('recipientEmail').value.trim();
    errorMsg.style.display = 'none';

    if (!email) return showError('Por favor, introduza o seu e-mail.');

    btnRequestOtp.disabled = true;
    btnRequestOtp.textContent = 'A verificar...';

    try {
        const res = await fetch(`/api/Secrets/${tokenId}/request-otp`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ recipientEmail: email })
        });
        const data = await parseResponseSafe(res);
        if (!res.ok) throw new Error(data.message || `Erro ao solicitar código (HTTP ${res.status}).`);

        requiresAccessPassword = Boolean(data.requiresAccessPassword);
        const accessPasswordGroup = document.getElementById('accessPasswordGroup');
        if (accessPasswordGroup) {
            accessPasswordGroup.style.display = requiresAccessPassword ? 'block' : 'none';
        }

        document.getElementById('step1').classList.remove('active');
        document.getElementById('step2').classList.add('active');
    } catch (err) {
        showError(err.message);
    } finally {
        btnRequestOtp.disabled = false;
        btnRequestOtp.textContent = 'Enviar Código de Verificação (OTP)';
    }
});

btnReveal.addEventListener('click', async () => {
    const otp = document.getElementById('otpCode').value.trim();
    const accessPasswordInput = document.getElementById('accessPassword');
    const accessPassword = accessPasswordInput ? accessPasswordInput.value.trim() : '';

    errorMsg.style.display = 'none';

    if (otp.length !== 6) return showError('O código OTP deve ter 6 dígitos.');
    if (requiresAccessPassword && !accessPassword) {
        return showError('Introduza a palavra-passe combinada com o remetente.');
    }

    btnReveal.disabled = true;
    btnReveal.textContent = 'A desencriptar...';

    let isDestroyed = false;

    try {
        const res = await fetch(`/api/Secrets/${tokenId}/reveal`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                otpCode: otp,
                accessPassword: accessPassword || null
            })
        });
        const data = await parseResponseSafe(res);

        if (!res.ok) {
            const msg = data.message || `Código inválido ou link expirado (HTTP ${res.status}).`;
            if (msg.includes('destruído')) {
                isDestroyed = true;
            }
            throw new Error(msg);
        }

        document.getElementById('revealedPassword').textContent = data.password;
        document.getElementById('step2').classList.remove('active');
        document.getElementById('step3').classList.add('active');
    } catch (err) {
        showError(err.message);
    } finally {
        if (!isDestroyed) {
            btnReveal.disabled = false;
            btnReveal.textContent = 'Desencriptar e Revelar Senha';
        } else {
            btnReveal.disabled = true;
            btnReveal.textContent = 'Segredo Destruído';
        }
    }
});