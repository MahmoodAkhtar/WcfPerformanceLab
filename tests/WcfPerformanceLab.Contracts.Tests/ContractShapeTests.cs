using System.Reflection;
using System.Runtime.Serialization;
using System.ServiceModel;
using WcfPerformanceLab.Contracts;

namespace WcfPerformanceLab.Contracts.Tests;

public sealed class ContractShapeTests
{
    [Fact]
    public void Customer_service_contract_exposes_the_expected_wire_identity()
    {
        var contract = typeof(ICustomerService).GetCustomAttribute<ServiceContractAttribute>();
        var operation = typeof(ICustomerService).GetMethod(nameof(ICustomerService.GetCustomer));

        Assert.Equal("urn:wcf-performance-lab:customer:v1", ContractMetadata.ServiceNamespace);
        Assert.Equal("CustomerService", ContractMetadata.CustomerServiceName);
        Assert.NotNull(contract);
        Assert.Equal(ContractMetadata.CustomerServiceName, contract.Name);
        Assert.Equal(ContractMetadata.ServiceNamespace, contract.Namespace);
        Assert.NotNull(operation);
        Assert.NotNull(operation.GetCustomAttribute<OperationContractAttribute>());
        Assert.Equal(typeof(CustomerResponse), operation.ReturnType);

        var parameter = Assert.Single(operation.GetParameters());
        Assert.Equal("request", parameter.Name);
        Assert.Equal(typeof(CustomerRequest), parameter.ParameterType);
    }

    [Fact]
    public void Customer_request_data_contract_keeps_stable_member_order()
    {
        AssertDataContract<CustomerRequest>("CustomerRequest");
        AssertDataMember<CustomerRequest>(nameof(CustomerRequest.CustomerId), order: 1, required: true);
        AssertDataMember<CustomerRequest>(nameof(CustomerRequest.PayloadSizeBytes), order: 2, required: true);
        AssertDataMember<CustomerRequest>(nameof(CustomerRequest.FakeDependencyDelayMilliseconds), order: 3, required: true);
        AssertDataMember<CustomerRequest>(nameof(CustomerRequest.CorrelationId), order: 4, required: false);
    }

    [Fact]
    public void Customer_response_data_contract_keeps_stable_member_order()
    {
        AssertDataContract<CustomerResponse>("CustomerResponse");
        AssertDataMember<CustomerResponse>(nameof(CustomerResponse.CustomerId), order: 1, required: true);
        AssertDataMember<CustomerResponse>(nameof(CustomerResponse.DisplayName), order: 2, required: true);
        AssertDataMember<CustomerResponse>(nameof(CustomerResponse.PayloadEcho), order: 3, required: true);
        AssertDataMember<CustomerResponse>(nameof(CustomerResponse.ProcessedUtc), order: 4, required: true);
    }

    [Fact]
    public void New_customer_response_has_non_null_string_defaults()
    {
        var response = new CustomerResponse();

        Assert.Equal(string.Empty, response.DisplayName);
        Assert.Equal(string.Empty, response.PayloadEcho);
    }

    private static void AssertDataContract<T>(string expectedName)
    {
        var attribute = typeof(T).GetCustomAttribute<DataContractAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal(expectedName, attribute.Name);
        Assert.Equal(ContractMetadata.ServiceNamespace, attribute.Namespace);
    }

    private static void AssertDataMember<T>(string propertyName, int order, bool required)
    {
        var property = typeof(T).GetProperty(propertyName);
        var attribute = property?.GetCustomAttribute<DataMemberAttribute>();

        Assert.NotNull(property);
        Assert.NotNull(attribute);
        Assert.Equal(order, attribute.Order);
        Assert.Equal(required, attribute.IsRequired);
    }
}
