namespace GymNetwork.Api.Models
{
    public class Member
    {
        public int MemberId { get; set; }
        public int GymId { get; set; } 
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public int Age { get; set; }
    }
}