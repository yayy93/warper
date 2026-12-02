package com.warper.backend.quiz;

import java.time.Instant;
import java.time.temporal.ChronoUnit;
import java.util.List;

import jakarta.validation.Valid;

import org.springframework.http.HttpStatus;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.ResponseStatus;
import org.springframework.web.bind.annotation.RestController;

import com.warper.backend.ApiException;
import com.warper.backend.content.EraCatalog;
import com.warper.backend.quiz.QuizDtos.QuizResponse;
import com.warper.backend.quiz.QuizDtos.QuizResultDto;
import com.warper.backend.quiz.QuizDtos.QuizResultRequest;
import com.warper.backend.quiz.QuizDtos.QuizResultsResponse;

@RestController
public class QuizController {

    private final QuizBank bank;
    private final EraCatalog eras;
    private final QuizResultRepository results;

    public QuizController(QuizBank bank, EraCatalog eras, QuizResultRepository results) {
        this.bank = bank;
        this.eras = eras;
        this.results = results;
    }

    @GetMapping("/api/quizzes/{eraId}")
    public QuizResponse quiz(@PathVariable String eraId) {
        return bank.forEra(eraId)
                .map(qs -> new QuizResponse(eraId, qs))
                .orElseThrow(() -> ApiException.notFound("No quiz for era '" + eraId + "'"));
    }

    @PostMapping("/api/quiz-results")
    @ResponseStatus(HttpStatus.CREATED)
    @Transactional
    public QuizResultDto submit(@Valid @RequestBody QuizResultRequest req) {
        if (req.score() > req.total()) {
            throw ApiException.badRequest("score must not exceed total");
        }
        if (!eras.exists(req.eraId())) {
            throw ApiException.badRequest("Unknown eraId '" + req.eraId() + "'");
        }
        List<QuizResultEntity.Answer> answers = req.answers() == null ? List.of()
                : req.answers().stream()
                        .map(a -> new QuizResultEntity.Answer(a.questionId(), a.choiceIndex(), a.correct()))
                        .toList();
        QuizResultEntity saved = results.save(new QuizResultEntity(
                req.playerId(), req.eraId(), req.score(), req.total(), answers,
                Instant.now().truncatedTo(ChronoUnit.MILLIS)));
        return QuizResultDto.from(saved);
    }

    @GetMapping("/api/players/{playerId}/quiz-results")
    @Transactional(readOnly = true)
    public QuizResultsResponse history(@PathVariable String playerId) {
        return new QuizResultsResponse(results.findByPlayerIdOrderBySubmittedAtDescIdDesc(playerId).stream()
                .map(QuizResultDto::from)
                .toList());
    }
}
