using Microsoft.Extensions.Logging.Abstractions;
using ScienceActivityAgent.Application.Ports;
using ScienceActivityAgent.Application.Services;
using ScienceActivityAgent.Domain.Models;
using ScienceActivityAgent.Domain.Validation;
using ScienceActivityAgent.Tests.Unit.Fixtures;

namespace ScienceActivityAgent.Tests.Unit.Application;

public class ActivityServiceTests
{
    private static readonly ActivityRequest VolcanoRequest = new("volcanes", 8, 20, 45, null);

    [Fact]
    public async Task Generate_completes_when_first_proposal_is_valid()
    {
        var agent = new FakeAgent(ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 15, 20, 10));
        var repository = new FakeRepository();
        var service = CreateService(agent, new FakeCatalog(ExperimentFixtures.Volcano()), repository);

        var outcome = await service.GenerateAsync(VolcanoRequest, CancellationToken.None);

        Assert.Null(outcome.Failure);
        Assert.NotNull(outcome.Plan);
        Assert.Equal(ExperimentFixtures.VolcanoId, outcome.Plan!.ExperimentId);
        Assert.Equal(1, agent.CallCount);
        Assert.Single(repository.Items);
        Assert.Equal("completed", repository.Items.Single().Status);
    }

    [Fact]
    public async Task Generate_retries_once_with_validation_feedback_after_invalid_schedule()
    {
        var agent = new FakeAgent(
            ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 15, 20, 5),
            ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 15, 20, 10));
        var service = CreateService(agent, new FakeCatalog(ExperimentFixtures.Volcano()), new FakeRepository());

        var outcome = await service.GenerateAsync(VolcanoRequest, CancellationToken.None);

        Assert.NotNull(outcome.Plan);
        Assert.Equal(2, agent.CallCount);
        Assert.Null(agent.Tasks[0].CorrectionFeedback);
        Assert.Contains("45", agent.Tasks[1].CorrectionFeedback);
    }

    [Fact]
    public async Task Generate_is_rejected_after_one_failed_correction_and_nothing_is_saved()
    {
        var agent = new FakeAgent(
            ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 10),
            ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 20));
        var repository = new FakeRepository();
        var service = CreateService(agent, new FakeCatalog(ExperimentFixtures.Volcano()), repository);

        var outcome = await service.GenerateAsync(VolcanoRequest, CancellationToken.None);

        Assert.Null(outcome.Plan);
        Assert.NotNull(outcome.Validation);
        Assert.Contains(outcome.Validation!.Errors, e => e.Code == ValidationCodes.ScheduleSumMismatch);
        Assert.Equal(2, agent.CallCount);
        Assert.Empty(repository.Items);
    }

    [Fact]
    public async Task Generate_reports_controlled_failure_when_experiment_details_cannot_be_read()
    {
        var agent = new FakeAgent(ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 45));
        var catalog = new FakeCatalog(ExperimentFixtures.Volcano()) { Failure = new InvalidOperationException("fallo inducido") };
        var service = CreateService(agent, catalog, new FakeRepository());

        var outcome = await service.GenerateAsync(VolcanoRequest, CancellationToken.None);

        Assert.Equal(OperationFailureCodes.ExperimentDetailsUnavailable, outcome.Failure?.Code);
        Assert.NotEmpty(outcome.ExecutionId);
    }

    [Fact]
    public async Task Adapt_keeps_experiment_materials_and_instructions_and_bumps_version()
    {
        var repository = new FakeRepository();
        var agent = new FakeAgent(
            ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 10, 25, 10),
            ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 10, 25, 10));
        var service = CreateService(agent, new FakeCatalog(ExperimentFixtures.Volcano()), repository);
        var parent = await service.GenerateAsync(VolcanoRequest, CancellationToken.None);

        var adapted = await service.AdaptAsync(parent.Plan!.ActivityId, new AdaptationRequest(14, null, "advanced", KeepExperiment: true), CancellationToken.None);

        Assert.Null(adapted.Failure);
        Assert.Equal(ExperimentFixtures.VolcanoId, adapted.Plan!.ExperimentId);
        Assert.Equal(parent.Plan.Materials, adapted.Plan.Materials);
        Assert.Equal(parent.Plan.Instructions, adapted.Plan.Instructions);
        Assert.Equal(14, adapted.Plan.Age);
        Assert.Equal(2, repository.Items.Single(i => i.ActivityId == adapted.Plan.ActivityId).Version);
        Assert.Equal(parent.Plan.ActivityId, repository.Items.Single(i => i.ActivityId == adapted.Plan.ActivityId).ParentActivityId);
        Assert.Equal(ExperimentFixtures.VolcanoId, agent.Tasks[1].RequiredExperimentId);
    }

    [Fact]
    public async Task Adapt_rejects_a_proposal_that_changes_the_experiment()
    {
        var repository = new FakeRepository();
        var catalog = new FakeCatalog(ExperimentFixtures.Volcano());
        var parent = await CreateService(new FakeAgent(ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 45)), catalog, repository)
            .GenerateAsync(VolcanoRequest, CancellationToken.None);

        catalog.Add(ExperimentFixtures.Volcano() with { Id = "exp-otro-999" });
        var adaptAgent = new FakeAgent(
            ExperimentFixtures.Proposal("exp-otro-999", 45),
            ExperimentFixtures.Proposal("exp-otro-999", 45));

        var outcome = await CreateService(adaptAgent, catalog, repository)
            .AdaptAsync(parent.Plan!.ActivityId, new AdaptationRequest(14, null, "advanced", KeepExperiment: true), CancellationToken.None);

        Assert.Null(outcome.Plan);
        Assert.Contains(outcome.Validation!.Errors, e => e.Code == ValidationCodes.ExperimentChanged);
        Assert.Single(repository.Items);
    }

    [Fact]
    public async Task Adapt_reports_not_found_for_unknown_activity()
    {
        var service = CreateService(new FakeAgent(), new FakeCatalog(ExperimentFixtures.Volcano()), new FakeRepository());

        var outcome = await service.AdaptAsync("no-existe", new AdaptationRequest(14, null, "advanced", KeepExperiment: true), CancellationToken.None);

        Assert.Equal(OperationFailureCodes.ActivityNotFound, outcome.Failure?.Code);
    }

    private static ActivityService CreateService(FakeAgent agent, FakeCatalog catalog, FakeRepository repository) =>
        new(agent, catalog, repository, new ActivityValidator(), NullLogger<ActivityService>.Instance);

    private sealed class FakeAgent(params ActivityProposal[] proposals) : IActivityAgent
    {
        private readonly Queue<ActivityProposal> queue = new(proposals);

        public List<AgentTask> Tasks { get; } = [];

        public int CallCount => Tasks.Count;

        public void Enqueue(ActivityProposal proposal) => queue.Enqueue(proposal);

        public Task<ActivityProposal?> ProposeAsync(AgentTask task, CancellationToken cancellationToken)
        {
            Tasks.Add(task);
            return Task.FromResult(queue.Count > 0 ? queue.Dequeue() : null);
        }
    }

    private sealed class FakeCatalog(params ExperimentRecord[] experiments) : IExperimentCatalog
    {
        private readonly Dictionary<string, ExperimentRecord> items = experiments.ToDictionary(e => e.Id);

        public Exception? Failure { get; init; }

        public void Add(ExperimentRecord experiment) => items[experiment.Id] = experiment;

        public Task<IReadOnlyList<ExperimentSearchHit>> SearchAsync(ExperimentSearchQuery query, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ExperimentSearchHit>>([]);

        public Task<ExperimentRecord?> GetByIdAsync(string id, CancellationToken cancellationToken)
        {
            if (Failure is not null)
            {
                throw Failure;
            }

            return Task.FromResult(items.GetValueOrDefault(id));
        }
    }

    private sealed class FakeRepository : IActivityRepository
    {
        public List<StoredActivity> Items { get; } = [];

        public Task SaveAsync(StoredActivity activity, CancellationToken cancellationToken)
        {
            Items.Add(activity);
            return Task.CompletedTask;
        }

        public Task<StoredActivity?> GetAsync(string activityId, CancellationToken cancellationToken) =>
            Task.FromResult(Items.FirstOrDefault(i => i.ActivityId == activityId));
    }
}
