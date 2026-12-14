using ScienceActivityAgent.Domain.Models;
using ScienceActivityAgent.Domain.Validation;
using ScienceActivityAgent.Tests.Unit.Fixtures;

namespace ScienceActivityAgent.Tests.Unit.Validation;

public class ActivityValidatorTests
{
    private readonly ActivityValidator validator = new();

    [Fact]
    public void Valid_activity_with_exact_schedule_passes()
    {
        var result = validator.Validate(8, 20, 45, ExperimentFixtures.Volcano(), ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 15, 20, 10));

        Assert.True(result.IsValid);
        Assert.Equal("ok", result.Status);
        Assert.True(result.HumanReviewRequired);
    }

    [Fact]
    public void Schedule_that_does_not_sum_exactly_is_an_error()
    {
        var result = validator.Validate(8, 20, 45, ExperimentFixtures.Volcano(), ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 15, 20, 5));

        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationCodes.ScheduleSumMismatch, error.Code);
        Assert.Contains("40", error.Message);
        Assert.Contains("45", error.Message);
    }

    [Fact]
    public void Non_reviewed_experiment_is_rejected()
    {
        var result = validator.Validate(8, 20, 45, ExperimentFixtures.Volcano(ReviewStatus.Pending), ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 45));

        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.ExperimentNotReviewed);
        Assert.Equal("error", result.Status);
    }

    [Fact]
    public void Missing_experiment_is_rejected()
    {
        var result = validator.Validate(8, 20, 45, null, ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 45));

        Assert.Equal(ValidationCodes.ExperimentNotFound, Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void Age_outside_experiment_range_is_rejected()
    {
        var result = validator.Validate(4, 20, 45, ExperimentFixtures.Volcano(), ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 45));

        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.AgeOutOfRange);
    }

    [Fact]
    public void Adaptation_that_changes_the_experiment_is_rejected()
    {
        var result = validator.Validate(14, 20, 45, ExperimentFixtures.Volcano(), ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 45), requiredExperimentId: "exp-otro-999");

        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.ExperimentChanged);
    }

    [Fact]
    public void Proposal_pointing_to_another_experiment_is_rejected()
    {
        var result = validator.Validate(8, 20, 45, ExperimentFixtures.Volcano(), ExperimentFixtures.Proposal("exp-otro-999", 45));

        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.ExperimentMismatch);
    }

    [Fact]
    public void Adaptation_without_questions_is_rejected_when_required()
    {
        var proposal = ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 45) with
        {
            PedagogicalAdaptation = new PedagogicalAdaptation("técnico", "advanced", [], [])
        };

        var result = validator.Validate(14, 20, 45, ExperimentFixtures.Volcano(), proposal, requireQuestions: true);

        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.MissingField);
    }

    [Fact]
    public void Different_duration_than_experiment_is_only_a_warning()
    {
        var result = validator.Validate(8, 20, 60, ExperimentFixtures.Volcano(), ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 60));

        Assert.True(result.IsValid);
        Assert.Equal("warning", result.Status);
        Assert.Single(result.Warnings);
    }

    [Fact]
    public void Participants_out_of_range_are_rejected()
    {
        var result = validator.Validate(8, 0, 45, ExperimentFixtures.Volcano(), ExperimentFixtures.Proposal(ExperimentFixtures.VolcanoId, 45));

        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.ParticipantsOutOfRange);
    }
}
