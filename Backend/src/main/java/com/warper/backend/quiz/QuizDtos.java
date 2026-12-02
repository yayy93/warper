package com.warper.backend.quiz;

import java.util.List;

import jakarta.validation.Valid;
import jakarta.validation.constraints.Min;
import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.NotNull;

import com.warper.backend.quiz.QuizBank.QuizQuestion;

/** JSON shapes for the quiz endpoints. Plain objects/arrays only, for Unity's JsonUtility. */
public final class QuizDtos {

    private QuizDtos() {}

    public record QuizResponse(String eraId, List<QuizQuestion> questions) {}

    public record AnswerDto(
            @NotBlank String questionId,
            @NotNull @Min(0) Integer choiceIndex,
            boolean correct) {}

    public record QuizResultRequest(
            @NotBlank String playerId,
            @NotBlank String eraId,
            @NotNull @Min(0) Integer score,
            @NotNull @Min(1) Integer total,
            List<@Valid @NotNull AnswerDto> answers) {}

    public record QuizResultDto(
            long id,
            String playerId,
            String eraId,
            int score,
            int total,
            List<AnswerDto> answers,
            String submittedAt) {

        static QuizResultDto from(QuizResultEntity e) {
            List<AnswerDto> answers = e.getAnswers().stream()
                    .map(a -> new AnswerDto(a.getQuestionId(), a.getChoiceIndex(), a.isCorrect()))
                    .toList();
            return new QuizResultDto(e.getId(), e.getPlayerId(), e.getEraId(), e.getScore(), e.getTotal(),
                    answers, e.getSubmittedAt().toString());
        }
    }

    public record QuizResultsResponse(List<QuizResultDto> results) {}
}
