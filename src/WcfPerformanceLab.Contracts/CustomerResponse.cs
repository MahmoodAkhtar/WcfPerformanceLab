using System;
using System.Runtime.Serialization;

namespace WcfPerformanceLab.Contracts;

[DataContract(Name = "CustomerResponse", Namespace = ContractMetadata.ServiceNamespace)]
public sealed class CustomerResponse
{
    [DataMember(Order = 1, IsRequired = true)]
    public int CustomerId { get; set; }

    [DataMember(Order = 2, IsRequired = true)]
    public string DisplayName { get; set; } = string.Empty;

    [DataMember(Order = 3, IsRequired = true)]
    public string PayloadEcho { get; set; } = string.Empty;

    [DataMember(Order = 4, IsRequired = true)]
    public DateTime ProcessedUtc { get; set; }
}
