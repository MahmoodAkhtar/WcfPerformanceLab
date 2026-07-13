using System.ServiceModel;

namespace WcfPerformanceLab.Contracts;

[ServiceContract(Name = ContractMetadata.CustomerServiceName, Namespace = ContractMetadata.ServiceNamespace)]
public interface ICustomerService
{
    [OperationContract]
    CustomerResponse GetCustomer(CustomerRequest request);
}
