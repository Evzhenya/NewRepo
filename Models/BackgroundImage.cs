using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models
{
    public class BackgroundImage
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string ImageName { get; set; } = string.Empty;

        [Required]
        public byte[] ImageData { get; set; } = Array.Empty<byte>();

        [Required]
        public string TabName { get; set; } = string.Empty;
    }
}