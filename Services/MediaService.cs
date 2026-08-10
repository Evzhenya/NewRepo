namespace WebApplication1.Services
{
    public class MediaService
    {
        private readonly IWebHostEnvironment _environment;

        public MediaService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public string SaveTempFile(byte[] fileData, string fileName)
        {
            var tempPath = Path.Combine(_environment.WebRootPath, "temp");
            if (!Directory.Exists(tempPath))
                Directory.CreateDirectory(tempPath);

            var uniqueFileName = $"{Guid.NewGuid()}_{fileName}";
            var filePath = Path.Combine(tempPath, uniqueFileName);

            System.IO.File.WriteAllBytes(filePath, fileData);
            return $"/temp/{uniqueFileName}";
        }

        public void DeleteTempFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                return;

            var fullPath = Path.Combine(_environment.WebRootPath, filePath.TrimStart('/'));
            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);
        }
    }
}