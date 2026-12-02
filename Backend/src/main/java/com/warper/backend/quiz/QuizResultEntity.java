package com.warper.backend.quiz;

import java.time.Instant;
import java.util.ArrayList;
import java.util.List;

import jakarta.persistence.CollectionTable;
import jakarta.persistence.Column;
import jakarta.persistence.ElementCollection;
import jakarta.persistence.Embeddable;
import jakarta.persistence.Entity;
import jakarta.persistence.FetchType;
import jakarta.persistence.GeneratedValue;
import jakarta.persistence.GenerationType;
import jakarta.persistence.Id;
import jakarta.persistence.Index;
import jakarta.persistence.JoinColumn;
import jakarta.persistence.OrderColumn;
import jakarta.persistence.Table;

@Entity
@Table(name = "quiz_result", indexes = @Index(name = "idx_quiz_result_player", columnList = "playerId"))
public class QuizResultEntity {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    @Column(nullable = false)
    private String playerId;

    @Column(nullable = false)
    private String eraId;

    private int score;
    private int total;

    @ElementCollection(fetch = FetchType.EAGER)
    @CollectionTable(name = "quiz_answer", joinColumns = @JoinColumn(name = "result_id"))
    @OrderColumn(name = "answer_order")
    private List<Answer> answers = new ArrayList<>();

    @Column(nullable = false)
    private Instant submittedAt;

    @Embeddable
    public static class Answer {
        private String questionId;
        private int choiceIndex;
        private boolean correct;

        protected Answer() {}

        public Answer(String questionId, int choiceIndex, boolean correct) {
            this.questionId = questionId;
            this.choiceIndex = choiceIndex;
            this.correct = correct;
        }

        public String getQuestionId() { return questionId; }
        public int getChoiceIndex() { return choiceIndex; }
        public boolean isCorrect() { return correct; }
    }

    protected QuizResultEntity() {}

    public QuizResultEntity(String playerId, String eraId, int score, int total, List<Answer> answers, Instant submittedAt) {
        this.playerId = playerId;
        this.eraId = eraId;
        this.score = score;
        this.total = total;
        this.answers = new ArrayList<>(answers);
        this.submittedAt = submittedAt;
    }

    public Long getId() { return id; }
    public String getPlayerId() { return playerId; }
    public String getEraId() { return eraId; }
    public int getScore() { return score; }
    public int getTotal() { return total; }
    public List<Answer> getAnswers() { return answers; }
    public Instant getSubmittedAt() { return submittedAt; }
}
