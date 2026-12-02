package com.warper.backend.quiz;

import java.util.List;

import org.springframework.data.jpa.repository.JpaRepository;

public interface QuizResultRepository extends JpaRepository<QuizResultEntity, Long> {

    List<QuizResultEntity> findByPlayerIdOrderBySubmittedAtDescIdDesc(String playerId);
}
