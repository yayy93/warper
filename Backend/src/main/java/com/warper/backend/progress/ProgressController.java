package com.warper.backend.progress;

import java.time.Instant;
import java.time.temporal.ChronoUnit;
import java.util.LinkedHashSet;
import java.util.List;

import jakarta.validation.Valid;

import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.PutMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

import com.warper.backend.ApiException;

@RestController
@RequestMapping("/api/players/{playerId}/progress")
public class ProgressController {

    /** updatedAt reported for players that have never synced. */
    static final String NEVER = Instant.EPOCH.toString();

    private final PlayerProgressRepository repo;

    public ProgressController(PlayerProgressRepository repo) {
        this.repo = repo;
    }

    @GetMapping
    @Transactional(readOnly = true)
    public PlayerProgressDto get(@PathVariable String playerId) {
        return repo.findById(playerId)
                .map(PlayerProgressDto::from)
                .orElseGet(() -> new PlayerProgressDto(playerId, List.of(), List.of(), List.of(), NEVER));
    }

    @PutMapping
    @Transactional
    public PlayerProgressDto put(@PathVariable String playerId, @Valid @RequestBody PlayerProgressDto body) {
        if (playerId.isBlank()) {
            throw ApiException.badRequest("playerId must not be blank");
        }
        if (body.playerId() != null && !body.playerId().isEmpty() && !body.playerId().equals(playerId)) {
            throw ApiException.badRequest("playerId in body does not match URL");
        }
        List<PlayerProgressEntity.Objective> objectives = body.objectives() == null ? List.of()
                : body.objectives().stream()
                        .map(o -> new PlayerProgressEntity.Objective(o.eraId(), o.objectiveId(), o.progress(), o.target(), o.completed()))
                        .toList();

        PlayerProgressEntity entity = repo.findById(playerId).orElseGet(() -> new PlayerProgressEntity(playerId));
        entity.replace(distinct(body.completedEras()), objectives, distinct(body.discoveries()),
                Instant.now().truncatedTo(ChronoUnit.MILLIS));
        return PlayerProgressDto.from(repo.save(entity));
    }

    private static List<String> distinct(List<String> values) {
        if (values == null) {
            return List.of();
        }
        return List.copyOf(new LinkedHashSet<>(values.stream().filter(v -> !v.isBlank()).toList()));
    }
}
