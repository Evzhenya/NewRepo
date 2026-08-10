using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models
{
    public class Person
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Инвентарный номер обязателен")]
        [Display(Name = "Инв. номер")]
        public string InventoryNumber { get; set; } = string.Empty;

        [Display(Name = "ФИО")]
        public string? FullName { get; set; }

        [Display(Name = "Даты жизни")]
        public string? LifeDates { get; set; }

        [Display(Name = "Должность в Глиц")]
        public string? Position { get; set; }

        [Display(Name = "Роль (боевой путь)")]
        public string? Role { get; set; }

        [Display(Name = "Награды")]
        public string? Awards { get; set; }

        [Display(Name = "Направление исследований")]
        public string? ResearchDirection { get; set; }

        [Display(Name = "Примечание")]
        public string? Note { get; set; }

        [Display(Name = "Видео")]
        public string? Video { get; set; }

        [Display(Name = "Комментарий музейного работника")]
        public string? MuseumComment { get; set; }

        [Display(Name = "Аудио комментарий")]
        public byte[]? MuseumCommentAudio { get; set; }

        [Display(Name = "Комментарий офицера")]
        public string? OfficerComment { get; set; }

        [Display(Name = "Фото")]
        public byte[]? Photo { get; set; }

        public virtual ICollection<Video> Videos { get; set; } = new List<Video>();
    }
}