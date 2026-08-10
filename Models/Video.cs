using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication1.Models
{
    public class Video
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Название обязательно")]
        [Display(Name = "Название")]
        public string Title { get; set; } = string.Empty;

        [Display(Name = "Описание")]
        public string? Description { get; set; }

        [Display(Name = "Длительность")]
        public string? Duration { get; set; }

        [Display(Name = "Видео")]
        public byte[]? VideoData { get; set; }

        [Display(Name = "Имя файла")]
        public string? FileName { get; set; }

        [Display(Name = "ФИО сотрудника")]
        public string? PersonFullName { get; set; }

        [Display(Name = "Сотрудник")]
        public int? PersonId { get; set; }

        [ForeignKey("PersonId")]
        public virtual Person? Person { get; set; }
    }
}