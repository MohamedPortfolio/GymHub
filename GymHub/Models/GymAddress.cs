namespace GymHub.Models
{
    public enum Governorate
    {
        Cairo, Giza, Alexandria, Qalyubia, Aswan, Asyut,
        Faiyum, Damietta, Dakahlia, AshSharqia, Beheira,
        Minya, Monufia, NewValley, NorthSinai, PortSaid,
        Matruh, Luxor, KafrElSheikh, Ismailia, Gharbia,
        RedSea, BeniSuef, Sohag, Qena, SouthSinai
    }

    public class GymAddress
    {
        [Key]
        public int Id { get; set; }
        public Governorate Governorate { get; set; }
        public string City { get; set; }
        public string? Street { get; set; }
        public int GymId { get; set; }
        [ForeignKey(nameof(GymId))]
        public Gym Gym { get; set; }
    }
}
