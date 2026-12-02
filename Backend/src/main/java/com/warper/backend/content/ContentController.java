package com.warper.backend.content;

import java.util.List;

import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/content")
public class ContentController {

    public record ErasResponse(List<EraContent> eras) {}

    private final EraCatalog catalog;

    public ContentController(EraCatalog catalog) {
        this.catalog = catalog;
    }

    @GetMapping("/eras")
    public ErasResponse eras() {
        return new ErasResponse(catalog.all());
    }
}
