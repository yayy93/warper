package com.warper.backend;

import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
public class HealthController {

    public record Health(String status, String version) {}

    @GetMapping("/api/health")
    public Health health() {
        return new Health("ok", "1.0.0");
    }
}
