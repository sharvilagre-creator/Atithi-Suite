using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessE2ETests
{
    [Fact]
    public void Direct_customer_booking_scenario_covers_full_go_live_flow()
    {
        var scenario = ProductionReadinessE2EScenario.DirectCustomerBooking();

        Assert.Equal("Direct customer booking", scenario.Name);
        Assert.Contains(scenario.Steps, step => step.Name == "Search availability");
        Assert.Contains(scenario.Steps, step => step.Name == "Pay online");
        Assert.Contains(scenario.Steps, step => step.Name == "Invoice generated");
        Assert.Contains(scenario.Steps, step => step.Name == "Room available again");
    }

    [Fact]
    public void Walk_in_cancellation_no_show_and_maintenance_scenarios_are_defined()
    {
        var scenarios = new[]
        {
            ProductionReadinessE2EScenario.WalkInBooking(),
            ProductionReadinessE2EScenario.CancellationRefund(),
            ProductionReadinessE2EScenario.NoShow(),
            ProductionReadinessE2EScenario.MaintenanceBlock()
        };

        Assert.Contains(scenarios, scenario => scenario.Name == "Walk-in booking" && scenario.Steps.Any(step => step.Name == "Collect payment"));
        Assert.Contains(scenarios, scenario => scenario.Name == "Cancellation and refund" && scenario.Steps.Any(step => step.Name == "Process refund"));
        Assert.Contains(scenarios, scenario => scenario.Name == "No-show" && scenario.Steps.Any(step => step.Name == "Apply no-show charge"));
        Assert.Contains(scenarios, scenario => scenario.Name == "Maintenance block" && scenario.Steps.Any(step => step.Name == "Availability search excludes room"));
    }
}
