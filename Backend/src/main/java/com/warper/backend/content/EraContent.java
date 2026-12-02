package com.warper.backend.content;

/** Static description of one time-travel destination. {@code ma} = millions of years ago. */
public record EraContent(
        String id,
        String title,
        int ma,
        String period,
        String summary,
        String confidence,
        String confidenceNote) {}
