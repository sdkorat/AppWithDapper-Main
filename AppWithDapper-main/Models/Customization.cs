using System.ComponentModel.DataAnnotations.Schema;

namespace AppWithDapper.Models
{
    public class Customization
    {
        public int Id { get; set; }
        public string Carousel1 { get; set; }
        public string Carousel2 { get; set; }
        public string Carousel3 { get; set; }

        public string Youtube1 { get; set; }
        public string Youtube2 { get; set; }
        public string Youtube3 { get; set; }
        public string Review1 { get; set; }
        public string Review2 { get; set; }
        public string Review3 { get; set; }

        public bool IsActive { get; set; }

    }
}
