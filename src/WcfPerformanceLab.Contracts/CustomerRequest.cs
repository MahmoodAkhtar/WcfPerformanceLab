using System.Runtime.Serialization;

namespace WcfPerformanceLab.Contracts;

[DataContract(Name = "CustomerRequest", Namespace = ContractMetadata.ServiceNamespace)]
public sealed class CustomerRequest
{
    [DataMember(Order = 1, IsRequired = true)]
    public int CustomerId { get; set; }

    [DataMember(Order = 2, IsRequired = true)]
    public int PayloadSizeBytes { get; set; }

    [DataMember(Order = 3, IsRequired = true)]
    public int FakeDependencyDelayMilliseconds { get; set; }

    [DataMember(Order = 4, IsRequired = false)]
    public string? CorrelationId { get; set; }
}
