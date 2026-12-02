# Warper: Deep Time — optional backend

A small Spring Boot service that the Unity game (Meta Quest 3) **can** sync with. It serves era content and
quizzes and stores player progress and quiz results in a file-based H2 database.

> **The game does not need this server.** Warper runs fully offline with built-in content. It only talks to
> this backend when **"Backend URL"** is enabled/filled in in the game's `BackendClient` settings.
> On a Quest headset, `localhost` means the headset itself, so use your PC's LAN IP instead,
> e.g. `http://192.168.1.42:8080` (find it with `ipconfig getifaddr en0` on macOS or `ipconfig` on Windows).
> Both devices must be on the same network, and your firewall must allow inbound connections on port 8080.

## Requirements

- JDK 21 or newer (tested with JDK 26). No Maven install needed: the Maven wrapper (`./mvnw`) downloads Maven 3.9.x.
- Spring Boot 4.1.1, Hibernate 7, H2.

## Run

```bash
cd Backend
./mvnw spring-boot:run          # starts on http://localhost:8080
./mvnw test                     # MockMvc tests (in-memory DB)
./mvnw package && java -jar target/warper-backend-1.0.0.jar   # standalone jar
```

Data is stored in `./data/warper.mv.db` (relative to the directory you start the server from), so progress
survives restarts. Delete the `data/` folder to reset. CORS is open to all origins (for WebGL builds).

## Endpoints

| Method | Path                                   | Description                                                  |
|--------|----------------------------------------|--------------------------------------------------------------|
| GET    | `/api/health`                          | `{"status":"ok","version":"1.0.0"}`                          |
| GET    | `/api/content/eras`                    | `{"eras":[EraContent...]}` — the 6 destinations              |
| GET    | `/api/quizzes/{eraId}`                 | 4 multiple-choice questions; 404 `{"error":...}` if unknown  |
| GET    | `/api/players/{playerId}/progress`     | Player progress; empty object for unknown players            |
| PUT    | `/api/players/{playerId}/progress`     | Replace (upsert) the player's progress; returns saved state  |
| POST   | `/api/quiz-results`                    | Record a quiz attempt; `201` with `id` and `submittedAt`     |
| GET    | `/api/players/{playerId}/quiz-results` | `{"results":[...]}`, newest first                            |

Era ids: `present`, `pangaea`, `triassic`, `jurassic`, `eocene`, `pliocene` (quizzes exist for all but `present`).

All JSON uses plain objects and arrays with camelCase names, which Unity's `JsonUtility` can read. Arrays are
always present (empty rather than `null`). Errors are `{"error":"..."}` with a 4xx status: `400` for invalid
bodies (missing ids, `score > total`, unknown `eraId`, malformed JSON), `404` for unknown quizzes/routes.

### Shapes

```text
EraContent     {id, title, ma, period, summary, confidence: "high"|"medium"|"low", confidenceNote}
Quiz           {eraId, questions: [{id, prompt, choices[4], correctIndex, explanation}]}
PlayerProgress {playerId, completedEras[], objectives: [{eraId, objectiveId, progress, target, completed}],
                discoveries[], updatedAt}
QuizResult     {id, playerId, eraId, score, total, answers: [{questionId, choiceIndex, correct}], submittedAt}
```

On `PUT`, the path `playerId` wins (a different non-empty `playerId` in the body gives `400`), `updatedAt` in
the body is ignored and the server stamps the time (ISO-8601 UTC), and duplicate era/discovery ids are
removed. Players who have never synced report `updatedAt` = `1970-01-01T00:00:00Z`.

## curl examples

```bash
curl http://localhost:8080/api/health
curl http://localhost:8080/api/content/eras
curl http://localhost:8080/api/quizzes/pliocene

curl http://localhost:8080/api/players/player-123/progress

curl -X PUT http://localhost:8080/api/players/player-123/progress \
  -H 'Content-Type: application/json' \
  -d '{"playerId":"player-123","completedEras":["pangaea"],
       "objectives":[{"eraId":"pangaea","objectiveId":"find-meganeura","progress":1,"target":1,"completed":true}],
       "discoveries":["meganeura"],"updatedAt":""}'

curl -X POST http://localhost:8080/api/quiz-results \
  -H 'Content-Type: application/json' \
  -d '{"playerId":"player-123","eraId":"pangaea","score":3,"total":4,
       "answers":[{"questionId":"pangaea-1","choiceIndex":1,"correct":true}]}'

curl http://localhost:8080/api/players/player-123/quiz-results
```

## Layout

```text
src/main/java/com/warper/backend/
  WarperBackendApplication, HealthController, WebConfig (CORS), ApiException(+Handler)
  content/   EraCatalog (seeded eras), ContentController
  quiz/      QuizBank (seeded questions), QuizController, QuizResultEntity/Repository, QuizDtos
  progress/  PlayerProgressEntity/Repository, PlayerProgressDto, ProgressController
```

There is no authentication: `playerId` is trusted. Run it only on a trusted local network.
