using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SistemaSeguroSenhas.Core.Interfaces;

public interface IQrCodeService
{
    /// <summary>
    /// Gera uma imagem QR Code em formato PNG (array de bytes) a partir de uma URL ou texto.
    /// </summary>
    byte[] GenerateQrCodePng(string content);
}
