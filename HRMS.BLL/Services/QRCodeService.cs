using QRCoder;


namespace HRMS.BLL.Services
{
    public class QRCodeService
    {
        public byte[] GenerateQRCode(string text)
        {
            using QRCodeGenerator generator = new QRCodeGenerator();

            QRCodeData data = generator.CreateQrCode(
                text,
                QRCodeGenerator.ECCLevel.Q);

            PngByteQRCode qrCode = new PngByteQRCode(data);

            return qrCode.GetGraphic(20);
        }
    }
}