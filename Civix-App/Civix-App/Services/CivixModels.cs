using System.Collections.Generic;
using System.Runtime.Serialization;

namespace CivixApp.Services
{
    [DataContract]
    public sealed class CategoryDto
    {
        [DataMember(Name = "id", IsRequired = true)]
        public long Id { get; private set; }

        [DataMember(Name = "slug", IsRequired = true)]
        public string Slug { get; private set; }

        [DataMember(Name = "short_name", IsRequired = true)]
        public string ShortName { get; private set; }

        [DataMember(Name = "name", IsRequired = true)]
        public string Name { get; private set; }

        [DataMember(Name = "description", IsRequired = true)]
        public string Description { get; private set; }

        [DataMember(Name = "icon_key", IsRequired = true)]
        public string IconKey { get; private set; }

        [DataMember(Name = "background_tone", IsRequired = true)]
        public string BackgroundTone { get; private set; }

        [DataMember(Name = "foreground_tone", IsRequired = true)]
        public string ForegroundTone { get; private set; }
    }

    [DataContract]
    public sealed class IncidentUpdateDto
    {
        [DataMember(Name = "id", IsRequired = true)]
        public long Id { get; private set; }

        [DataMember(Name = "title", IsRequired = true)]
        public string Title { get; private set; }

        [DataMember(Name = "description", IsRequired = true)]
        public string Description { get; private set; }

        [DataMember(Name = "status", IsRequired = true)]
        public string Status { get; private set; }

        [DataMember(Name = "created_at", IsRequired = true)]
        public long CreatedAt { get; private set; }
    }

    [DataContract]
    public class IncidentSummaryDto
    {
        [DataMember(Name = "id", IsRequired = true)]
        public long Id { get; private set; }

        [DataMember(Name = "reference_code", IsRequired = true)]
        public string ReferenceCode { get; private set; }

        [DataMember(Name = "category_id", IsRequired = true)]
        public long CategoryId { get; private set; }

        [DataMember(Name = "category_slug", IsRequired = true)]
        public string CategorySlug { get; private set; }

        [DataMember(Name = "category_short_name", IsRequired = true)]
        public string CategoryShortName { get; private set; }

        [DataMember(Name = "category_name", IsRequired = true)]
        public string CategoryName { get; private set; }

        [DataMember(Name = "category_icon_key", IsRequired = true)]
        public string CategoryIconKey { get; private set; }

        [DataMember(Name = "category_background_tone", IsRequired = true)]
        public string CategoryBackgroundTone { get; private set; }

        [DataMember(Name = "category_foreground_tone", IsRequired = true)]
        public string CategoryForegroundTone { get; private set; }

        [DataMember(Name = "title", IsRequired = true)]
        public string Title { get; private set; }

        [DataMember(Name = "description", IsRequired = true)]
        public string Description { get; private set; }

        [DataMember(Name = "location", IsRequired = true)]
        public string Location { get; private set; }

        [DataMember(Name = "latitude")]
        public double? Latitude { get; private set; }

        [DataMember(Name = "longitude")]
        public double? Longitude { get; private set; }

        [DataMember(Name = "status", IsRequired = true)]
        public string Status { get; private set; }

        [DataMember(Name = "photo_url")]
        public string PhotoUrl { get; private set; }

        [DataMember(Name = "confirmation_count", IsRequired = true)]
        public int ConfirmationCount { get; set; }

        [DataMember(Name = "confirmed_by_me", IsRequired = true)]
        public bool ConfirmedByMe { get; set; }

        [DataMember(Name = "created_at", IsRequired = true)]
        public long CreatedAt { get; private set; }

        [DataMember(Name = "updated_at", IsRequired = true)]
        public long UpdatedAt { get; private set; }
    }

    [DataContract]
    public sealed class IncidentDetailDto : IncidentSummaryDto
    {
        [DataMember(Name = "updates", IsRequired = true)]
        public List<IncidentUpdateDto> Updates { get; private set; }
    }

    [DataContract]
    public sealed class CreateIncidentRequest
    {
        [DataMember(Name = "category_id")]
        public long CategoryId { get; set; }

        [DataMember(Name = "title")]
        public string Title { get; set; }

        [DataMember(Name = "description")]
        public string Description { get; set; }

        [DataMember(Name = "location")]
        public string Location { get; set; }

        [DataMember(Name = "latitude", EmitDefaultValue = false)]
        public double? Latitude { get; set; }

        [DataMember(Name = "longitude", EmitDefaultValue = false)]
        public double? Longitude { get; set; }
    }

    [DataContract]
    public sealed class ConfirmationResponseDto
    {
        [DataMember(Name = "incident_id", IsRequired = true)]
        public long IncidentId { get; private set; }

        [DataMember(Name = "confirmation_count", IsRequired = true)]
        public int ConfirmationCount { get; private set; }

        [DataMember(Name = "confirmed_by_me", IsRequired = true)]
        public bool ConfirmedByMe { get; private set; }
    }
}
