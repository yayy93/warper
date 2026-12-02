package com.warper.backend;

import static org.hamcrest.Matchers.containsString;
import static org.hamcrest.Matchers.everyItem;
import static org.hamcrest.Matchers.hasSize;
import static org.hamcrest.Matchers.is;
import static org.hamcrest.Matchers.notNullValue;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.get;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.options;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.post;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.put;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.header;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.jsonPath;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.status;

import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.boot.webmvc.test.autoconfigure.AutoConfigureMockMvc;
import org.springframework.http.MediaType;
import org.springframework.test.web.servlet.MockMvc;

@SpringBootTest
@AutoConfigureMockMvc
class ApiTests {

    @Autowired
    MockMvc mvc;

    // ---- health & content -------------------------------------------------

    @Test
    void health() throws Exception {
        mvc.perform(get("/api/health"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.status").value("ok"))
                .andExpect(jsonPath("$.version").value("1.0.0"));
    }

    @Test
    void erasListsAllSixInOrder() throws Exception {
        mvc.perform(get("/api/content/eras"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.eras", hasSize(6)))
                .andExpect(jsonPath("$.eras[*].id").value(org.hamcrest.Matchers.contains(
                        "present", "pangaea", "triassic", "jurassic", "eocene", "pliocene")))
                .andExpect(jsonPath("$.eras[1].ma").value(300))
                .andExpect(jsonPath("$.eras[5].ma").value(3))
                .andExpect(jsonPath("$.eras[*].confidence", everyItem(org.hamcrest.Matchers.in(
                        java.util.List.of("high", "medium", "low")))))
                .andExpect(jsonPath("$.eras[*].confidenceNote", everyItem(notNullValue())));
    }

    @Test
    void corsIsOpen() throws Exception {
        mvc.perform(options("/api/content/eras")
                        .header("Origin", "http://example.com")
                        .header("Access-Control-Request-Method", "GET"))
                .andExpect(status().isOk())
                .andExpect(header().exists("Access-Control-Allow-Origin"));
    }

    // ---- quizzes ------------------------------------------------------------

    @ParameterizedTest
    @ValueSource(strings = {"pangaea", "triassic", "jurassic", "eocene", "pliocene"})
    void quizHasFourWellFormedQuestions(String eraId) throws Exception {
        mvc.perform(get("/api/quizzes/" + eraId))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.eraId").value(eraId))
                .andExpect(jsonPath("$.questions", hasSize(4)))
                .andExpect(jsonPath("$.questions[0].choices", hasSize(4)))
                .andExpect(jsonPath("$.questions[1].choices", hasSize(4)))
                .andExpect(jsonPath("$.questions[2].choices", hasSize(4)))
                .andExpect(jsonPath("$.questions[3].choices", hasSize(4)))
                .andExpect(jsonPath("$.questions[*].correctIndex", everyItem(org.hamcrest.Matchers.lessThan(4))))
                .andExpect(jsonPath("$.questions[*].explanation", everyItem(notNullValue())));
    }

    @Test
    void unknownQuizEraIs404Json() throws Exception {
        mvc.perform(get("/api/quizzes/cretaceous"))
                .andExpect(status().isNotFound())
                .andExpect(jsonPath("$.error", containsString("cretaceous")));
        mvc.perform(get("/api/quizzes/present"))
                .andExpect(status().isNotFound())
                .andExpect(jsonPath("$.error").exists());
    }

    // ---- progress -----------------------------------------------------------

    @Test
    void unknownPlayerGetsEmptyProgress() throws Exception {
        mvc.perform(get("/api/players/nobody/progress"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.playerId").value("nobody"))
                .andExpect(jsonPath("$.completedEras", hasSize(0)))
                .andExpect(jsonPath("$.objectives", hasSize(0)))
                .andExpect(jsonPath("$.discoveries", hasSize(0)))
                .andExpect(jsonPath("$.updatedAt").isString());
    }

    @Test
    void putProgressUpsertsAndReplaces() throws Exception {
        String first = """
                {"playerId":"p1","completedEras":["pangaea"],
                 "objectives":[{"eraId":"pangaea","objectiveId":"find-meganeura","progress":1,"target":1,"completed":true}],
                 "discoveries":["meganeura","arthropleura"],"updatedAt":""}""";
        mvc.perform(put("/api/players/p1/progress").contentType(MediaType.APPLICATION_JSON).content(first))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.playerId").value("p1"))
                .andExpect(jsonPath("$.completedEras[0]").value("pangaea"))
                .andExpect(jsonPath("$.objectives[0].objectiveId").value("find-meganeura"))
                .andExpect(jsonPath("$.objectives[0].completed").value(true))
                .andExpect(jsonPath("$.discoveries", hasSize(2)))
                .andExpect(jsonPath("$.updatedAt", containsString("T")));

        String second = """
                {"completedEras":["pangaea","triassic"],"objectives":[],"discoveries":["eoraptor"]}""";
        mvc.perform(put("/api/players/p1/progress").contentType(MediaType.APPLICATION_JSON).content(second))
                .andExpect(status().isOk());

        mvc.perform(get("/api/players/p1/progress"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.completedEras", hasSize(2)))
                .andExpect(jsonPath("$.completedEras[1]").value("triassic"))
                .andExpect(jsonPath("$.objectives", hasSize(0)))
                .andExpect(jsonPath("$.discoveries", hasSize(1)))
                .andExpect(jsonPath("$.discoveries[0]").value("eoraptor"));
    }

    @Test
    void putProgressRejectsBadBodies() throws Exception {
        mvc.perform(put("/api/players/p2/progress").contentType(MediaType.APPLICATION_JSON)
                        .content("""
                                {"objectives":[{"eraId":"","objectiveId":"x","progress":0,"target":1,"completed":false}]}"""))
                .andExpect(status().isBadRequest())
                .andExpect(jsonPath("$.error", containsString("eraId")));
        mvc.perform(put("/api/players/p2/progress").contentType(MediaType.APPLICATION_JSON)
                        .content("{\"playerId\":\"someone-else\"}"))
                .andExpect(status().isBadRequest())
                .andExpect(jsonPath("$.error").exists());
        mvc.perform(put("/api/players/p2/progress").contentType(MediaType.APPLICATION_JSON).content("{not json"))
                .andExpect(status().isBadRequest())
                .andExpect(jsonPath("$.error").exists());
    }

    // ---- quiz results ---------------------------------------------------------

    private static String result(String player, String era, int score, int total) {
        return """
                {"playerId":"%s","eraId":"%s","score":%d,"total":%d,
                 "answers":[{"questionId":"%s-1","choiceIndex":1,"correct":true}]}"""
                .formatted(player, era, score, total, era);
    }

    @Test
    void postQuizResultReturns201AndHistoryIsNewestFirst() throws Exception {
        mvc.perform(post("/api/quiz-results").contentType(MediaType.APPLICATION_JSON)
                        .content(result("q1", "pangaea", 3, 4)))
                .andExpect(status().isCreated())
                .andExpect(jsonPath("$.id").isNumber())
                .andExpect(jsonPath("$.playerId").value("q1"))
                .andExpect(jsonPath("$.eraId").value("pangaea"))
                .andExpect(jsonPath("$.score").value(3))
                .andExpect(jsonPath("$.total").value(4))
                .andExpect(jsonPath("$.answers[0].questionId").value("pangaea-1"))
                .andExpect(jsonPath("$.answers[0].choiceIndex").value(1))
                .andExpect(jsonPath("$.answers[0].correct").value(true))
                .andExpect(jsonPath("$.submittedAt", containsString("T")));
        mvc.perform(post("/api/quiz-results").contentType(MediaType.APPLICATION_JSON)
                        .content(result("q1", "eocene", 4, 4)))
                .andExpect(status().isCreated());

        mvc.perform(get("/api/players/q1/quiz-results"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.results", hasSize(2)))
                .andExpect(jsonPath("$.results[0].eraId").value("eocene"))
                .andExpect(jsonPath("$.results[1].eraId").value("pangaea"));

        mvc.perform(get("/api/players/unknown-player/quiz-results"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.results", hasSize(0)));
    }

    @Test
    void quizResultWithoutAnswersGetsEmptyArray() throws Exception {
        mvc.perform(post("/api/quiz-results").contentType(MediaType.APPLICATION_JSON)
                        .content("{\"playerId\":\"q2\",\"eraId\":\"jurassic\",\"score\":0,\"total\":4}"))
                .andExpect(status().isCreated())
                .andExpect(jsonPath("$.answers", hasSize(0)));
    }

    @Test
    void quizResultValidation() throws Exception {
        mvc.perform(post("/api/quiz-results").contentType(MediaType.APPLICATION_JSON)
                        .content(result("q3", "pangaea", 5, 4)))
                .andExpect(status().isBadRequest())
                .andExpect(jsonPath("$.error", is("score must not exceed total")));
        mvc.perform(post("/api/quiz-results").contentType(MediaType.APPLICATION_JSON)
                        .content(result("", "pangaea", 1, 4)))
                .andExpect(status().isBadRequest())
                .andExpect(jsonPath("$.error", containsString("playerId")));
        mvc.perform(post("/api/quiz-results").contentType(MediaType.APPLICATION_JSON)
                        .content("{\"playerId\":\"q3\",\"score\":1,\"total\":4}"))
                .andExpect(status().isBadRequest())
                .andExpect(jsonPath("$.error", containsString("eraId")));
        mvc.perform(post("/api/quiz-results").contentType(MediaType.APPLICATION_JSON)
                        .content(result("q3", "atlantis", 1, 4)))
                .andExpect(status().isBadRequest())
                .andExpect(jsonPath("$.error", containsString("atlantis")));
    }
}
