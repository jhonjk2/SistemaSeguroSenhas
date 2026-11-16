using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using QRCoder;
using SistemaSeguroSenhas.Core.Interfaces;

namespace SistemaSeguroSenhas.Infrastructure.Services;

public class QrCodeService : IQrCodeService
{
    public byte[] GenerateQrCodePng(string content)
    {
        using var qrGenerator = new QRCodeGenerator();
        using var qrCodeData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(qrCodeData);

        // Retorna os bytes da imagem PNG com resolução de 20 pixels por módulo
        return qrCode.GetGraphic(20);
    }
}