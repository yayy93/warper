package com.warper.backend.quiz;

import java.util.List;
import java.util.Map;
import java.util.Optional;

import org.springframework.stereotype.Component;

/** Seeded multiple-choice questions, 4 per non-present era. */
@Component
public class QuizBank {

    public record QuizQuestion(String id, String prompt, List<String> choices, int correctIndex, String explanation) {}

    private static QuizQuestion q(String id, String prompt, int correctIndex, String explanation, String... choices) {
        return new QuizQuestion(id, prompt, List.of(choices), correctIndex, explanation);
    }

    private static final Map<String, List<QuizQuestion>> QUESTIONS = Map.of(
            "pangaea", List.of(
                    q("pangaea-1",
                            "Roughly how much oxygen did the Late Carboniferous atmosphere contain, according to most geochemical models?",
                            1,
                            "Carbon-cycle models (e.g. GEOCARBSULF) and charcoal abundance suggest O2 peaked around 30-35% in the "
                                    + "Late Carboniferous-Early Permian, well above today's 21%. The exact value is model-dependent.",
                            "About 21%, the same as today", "Roughly 30-35%", "Less than 10%", "About 50%"),
                    q("pangaea-2",
                            "Meganeura, one of the largest flying insects ever, had a wingspan of about...",
                            2,
                            "Meganeura was a griffinfly (a dragonfly relative) with a wingspan of roughly 65-70 cm. High oxygen "
                                    + "levels are one leading hypothesis for why insects could grow so large.",
                            "7 cm", "25 cm", "70 cm", "3 metres"),
                    q("pangaea-3",
                            "What was Arthropleura?",
                            0,
                            "Arthropleura was a giant myriapod (millipede relative) up to about 2.5 m long, the largest known "
                                    + "land invertebrate. It was most likely a herbivore of the forest floor.",
                            "A giant millipede relative over 2 metres long", "An early dinosaur",
                            "A flying reptile", "A giant freshwater fish"),
                    q("pangaea-4",
                            "Which plants built most of the Carboniferous coal swamps?",
                            3,
                            "Lycopsid trees such as Lepidodendron and Sigillaria dominated the coal swamps. Flowering plants and "
                                    + "grasses did not appear until the Cretaceous, over 150 million years later.",
                            "Flowering trees such as oaks", "Grasses", "Palm trees",
                            "Giant lycopsids such as Lepidodendron")),
            "triassic", List.of(
                    q("triassic-1",
                            "Which event about 252 million years ago cleared the way for the rise of the dinosaurs?",
                            0,
                            "The end-Permian mass extinction, linked to Siberian Traps volcanism, wiped out an estimated 80-90% "
                                    + "of marine species. Ecosystems took millions of years to recover, and archosaurs, including "
                                    + "the first dinosaurs, diversified in the aftermath.",
                            "The end-Permian mass extinction (the 'Great Dying')", "The Chicxulub asteroid impact",
                            "The Great Oxidation Event", "A Snowball Earth glaciation"),
                    q("triassic-2",
                            "Eoraptor, found in Argentina's Ischigualasto Formation, was...",
                            2,
                            "Eoraptor lunensis (~231 Ma) was a small, lightly built dinosaur about 1 m long. Its exact position "
                                    + "is debated; many recent analyses place it as an early sauropodomorph.",
                            "A giant long-necked sauropod", "A marine reptile",
                            "A small, early dinosaur about 1 metre long", "A mammal ancestor"),
                    q("triassic-3",
                            "Herrerasaurus was one of the largest predators of Ischigualasto. About how long could it grow?",
                            1,
                            "Herrerasaurus ischigualastensis reached roughly 4-6 m and was a bipedal carnivore, one of the "
                                    + "earliest large predatory dinosaurs.",
                            "About 50 cm", "About 4-6 metres", "About 15 metres", "About 30 metres"),
                    q("triassic-4",
                            "In the Ischigualasto ecosystem ~230 Ma, which animals were the most common large plant-eaters?",
                            3,
                            "Dinosaurs were still rare. Beak-snouted rhynchosaurs such as Hyperodapedon make up a large share of "
                                    + "the vertebrate fossils found there, alongside synapsids and other archosaurs.",
                            "Sauropod dinosaurs", "Horses", "Duck-billed dinosaurs", "Rhynchosaurs such as Hyperodapedon")),
            "jurassic", List.of(
                    q("jurassic-1",
                            "Where is the Late Jurassic Morrison Formation found today?",
                            0,
                            "The Morrison Formation spans the western United States (e.g. Colorado, Utah, Wyoming, Montana) and "
                                    + "has yielded Diplodocus, Apatosaurus, Brachiosaurus, Stegosaurus and Allosaurus.",
                            "Western North America", "Mongolia's Gobi Desert", "Southern Argentina", "Northern Australia"),
                    q("jurassic-2",
                            "Which of these long-necked dinosaurs lived in the Morrison Formation ecosystem?",
                            2,
                            "Diplodocus is a classic Morrison sauropod (~154-150 Ma). Triceratops and Tyrannosaurus lived near "
                                    + "the end of the Cretaceous, about 80 million years later; Velociraptor was a small Cretaceous "
                                    + "dromaeosaur from Asia.",
                            "Triceratops", "Tyrannosaurus", "Diplodocus", "Velociraptor"),
                    q("jurassic-3",
                            "As Pangaea broke apart during the Jurassic, which ocean was opening between North America and Africa?",
                            1,
                            "Rifting began in the Late Triassic and seafloor spreading in the Early Jurassic created the central "
                                    + "Atlantic Ocean. By 150 Ma it was a young, narrow ocean.",
                            "The Pacific Ocean", "The central Atlantic Ocean", "The Arctic Ocean", "The Indian Ocean"),
                    q("jurassic-4",
                            "What helped sauropods carry such enormously long necks?",
                            3,
                            "Sauropod vertebrae were pneumatic: hollowed out by extensions of a bird-like air-sac system, which "
                                    + "made the neck far lighter than solid bone would be.",
                            "Their necks had no bones", "They floated in water all the time",
                            "Their necks were supported by a second heart", "Air-filled (pneumatic) vertebrae linked to air sacs")),
            "eocene", List.of(
                    q("eocene-1",
                            "Which feature of Pakicetus's skull shows that it was an early whale?",
                            0,
                            "The involucrum, a thick, dense lip of bone on the ear's tympanic bulla, is found only in cetaceans. "
                                    + "Pakicetus has it, linking this four-legged land mammal to modern whales.",
                            "The involucrum, a thickened ear bone", "A blowhole on top of the head",
                            "Baleen plates in the mouth", "A fluked tail"),
                    q("eocene-2",
                            "Which living animals are the closest relatives of whales?",
                            2,
                            "Molecular data and fossils (such as the double-pulley ankle bone of early whales) show that whales "
                                    + "are even-toed ungulates; their closest living relatives are hippopotamuses.",
                            "Seals", "Sharks", "Hippopotamuses", "Otters"),
                    q("eocene-3",
                            "The Early Eocene Climatic Optimum (~53-49 Ma) was...",
                            1,
                            "The EECO was the warmest sustained interval of the last 66 million years, with high CO2, no "
                                    + "permanent polar ice sheets and warm conditions reaching the Arctic.",
                            "A major ice age", "The warmest sustained interval of the Cenozoic, with no permanent polar ice",
                            "A period of intense cold caused by an asteroid", "The time when grasslands first covered Earth"),
                    q("eocene-4",
                            "About 40 million years ago, which whale was fully aquatic but still had tiny hind legs?",
                            3,
                            "Basilosaurus was a fully marine whale up to ~18 m long with small, vestigial hind limbs: a snapshot "
                                    + "of the land-to-sea transition that began with animals like Pakicetus and Ambulocetus.",
                            "Pakicetus", "Mosasaurus", "Megalodon", "Basilosaurus")),
            "pliocene", List.of(
                    q("pliocene-1",
                            "What do the 3.66-million-year-old Laetoli footprints in Tanzania show?",
                            0,
                            "The trails, preserved in volcanic ash, show an upright, bipedal gait with a heel strike and a big "
                                    + "toe in line with the other toes, most likely made by Australopithecus afarensis.",
                            "Early hominins walked upright on two legs", "Dinosaurs lived alongside humans",
                            "Early hominins mainly walked on their knuckles", "Hominins had already reached Europe"),
                    q("pliocene-2",
                            "Lucy (AL 288-1), found at Hadar, Ethiopia in 1974, is about how old?",
                            1,
                            "Lucy is dated to about 3.2 million years ago using volcanic layers above and below the fossil. About "
                                    + "40% of her skeleton was recovered.",
                            "10,000 years", "3.2 million years", "66 million years", "300,000 years"),
                    q("pliocene-3",
                            "Which skeletal feature is evidence that Australopithecus afarensis walked on two legs?",
                            2,
                            "The femur angles inward toward the knee (the valgus or bicondylar angle), keeping the feet under the "
                                    + "body. A short, broad pelvis and a forward-placed foramen magnum also point to upright walking.",
                            "Very long arms", "Large canine teeth",
                            "A thigh bone angled inward toward the knee", "A grasping, opposable big toe"),
                    q("pliocene-4",
                            "What kind of landscape did Australopithecus afarensis live in at Hadar?",
                            3,
                            "Fossil pollen, animal remains and soil chemistry show a mosaic of woodland, bushland, grassland and "
                                    + "riverside forest, not only open savanna.",
                            "Dense ice sheets", "Pure sandy desert", "Only open grassland savanna",
                            "A mosaic of woodland, grassland and riverside forest")));

    public Optional<List<QuizQuestion>> forEra(String eraId) {
        return Optional.ofNullable(eraId == null ? null : QUESTIONS.get(eraId));
    }
}
