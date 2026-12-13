namespace GymMembership.API.Services
{
    /// <summary>
    /// Thrown when a member is created or updated with a phone number that already
    /// belongs to another member.
    /// </summary>
    public class DuplicatePhoneException : Exception
    {
        public DuplicatePhoneException(string phone)
            : base($"A member with phone number '{phone}' already exists.")
        {
            Phone = phone;
        }

        public string Phone { get; }
    }
}
