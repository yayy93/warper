package com.warper.backend.progress;

import java.time.Instant;
import java.util.ArrayList;
import java.util.List;

import jakarta.persistence.CollectionTable;
import jakarta.persistence.Column;
import jakarta.persistence.ElementCollection;
import jakarta.persistence.Embeddable;
import jakarta.persistence.Entity;
import jakarta.persistence.FetchType;
import jakarta.persistence.Id;
import jakarta.persistence.JoinColumn;
import jakarta.persistence.OrderColumn;
import jakarta.persistence.Table;

@Entity
@Table(name = "player_progress")
public class PlayerProgressEntity {

    @Id
    private String playerId;

    @ElementCollection(fetch = FetchType.EAGER)
    @CollectionTable(name = "progress_completed_era", joinColumns = @JoinColumn(name = "player_id"))
    @OrderColumn(name = "position")
    @Column(name = "era_id", nullable = false)
    private List<String> completedEras = new ArrayList<>();

    @ElementCollection(fetch = FetchType.EAGER)
    @CollectionTable(name = "progress_objective", joinColumns = @JoinColumn(name = "player_id"))
    @OrderColumn(name = "position")
    private List<Objective> objectives = new ArrayList<>();

    @ElementCollection(fetch = FetchType.EAGER)
    @CollectionTable(name = "progress_discovery", joinColumns = @JoinColumn(name = "player_id"))
    @OrderColumn(name = "position")
    @Column(name = "discovery", nullable = false)
    private List<String> discoveries = new ArrayList<>();

    @Column(nullable = false)
    private Instant updatedAt;

    @Embeddable
    public static class Objective {
        @Column(nullable = false)
        private String eraId;
        @Column(nullable = false)
        private String objectiveId;
        private int progress;
        private int target;
        private boolean completed;

        protected Objective() {}

        public Objective(String eraId, String objectiveId, int progress, int target, boolean completed) {
            this.eraId = eraId;
            this.objectiveId = objectiveId;
            this.progress = progress;
            this.target = target;
            this.completed = completed;
        }

        public String getEraId() { return eraId; }
        public String getObjectiveId() { return objectiveId; }
        public int getProgress() { return progress; }
        public int getTarget() { return target; }
        public boolean isCompleted() { return completed; }
    }

    protected PlayerProgressEntity() {}

    public PlayerProgressEntity(String playerId) {
        this.playerId = playerId;
    }

    /** Replace the whole stored state (PUT semantics). */
    public void replace(List<String> completedEras, List<Objective> objectives, List<String> discoveries, Instant updatedAt) {
        this.completedEras.clear();
        this.completedEras.addAll(completedEras);
        this.objectives.clear();
        this.objectives.addAll(objectives);
        this.discoveries.clear();
        this.discoveries.addAll(discoveries);
        this.updatedAt = updatedAt;
    }

    public String getPlayerId() { return playerId; }
    public List<String> getCompletedEras() { return completedEras; }
    public List<Objective> getObjectives() { return objectives; }
    public List<String> getDiscoveries() { return discoveries; }
    public Instant getUpdatedAt() { return updatedAt; }
}
