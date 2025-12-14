namespace GymNetwork.Api.Models
{
    public class Gym
    {
        public int GymId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
    }
}