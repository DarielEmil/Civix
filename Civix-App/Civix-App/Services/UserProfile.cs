using System.Runtime.Serialization;

namespace CivixApp.Services
{
    [DataContract]
    public sealed class UserProfile
    {
        [DataMember(Name = "id", IsRequired = true)]
        public long Id { get; private set; }

        [DataMember(Name = "full_name", IsRequired = true)]
        public string FullName { get; private set; }

        [DataMember(Name = "email", IsRequired = true)]
        public string Email { get; private set; }

        [DataMember(Name = "location")]
        public string Location { get; private set; }
    }
}
