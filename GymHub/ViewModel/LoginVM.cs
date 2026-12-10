namespace GymHub.ViewModel
{
    public class LoginVM
    {
        public string UserNameOrEmail { get; set; }

        [DataType(DataType.Password)]
        public string Password{ get; set; }

        public bool RememberMe { get; set; }

    }
}
