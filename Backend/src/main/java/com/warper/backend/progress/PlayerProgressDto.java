package com.warper.backend.progress;

import java.util.List;

import jakarta.validation.Valid;
import jakarta.validation.constraints.Min;
import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.NotNull;

/**
 * Wire format for a player's progress. Used for both the PUT body and all responses.
 * On input, playerId is optional (the path wins) and updatedAt is ignored (the server stamps it).
 */
public record PlayerProgressDto(
        String playerId,
        List<@NotNull String> completedEras,
        List<@Valid @NotNull ObjectiveDto> objectives,
        List<@NotNull String> discoveries,
        String updatedAt) {

    public record ObjectiveDto(
            @NotBlank String eraId,
            @NotBlank String objectiveId,
            @Min(0) int progress,
            @Min(0) int target,
            boolean completed) {}

    static PlayerProgressDto from(PlayerProgressEntity e) {
        return new PlayerProgressDto(
                e.getPlayerId(),
                List.copyOf(e.getCompletedEras()),
                e.getObjectives().stream()
                        .map(o -> new ObjectiveDto(o.getEraId(), o.getObjectiveId(), o.getProgress(), o.getTarget(), o.isCompleted()))
                        .toList(),
                List.copyOf(e.getDiscoveries()),
                e.getUpdatedAt().toString());
    }
}
