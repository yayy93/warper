package com.warper.backend.content;

import java.util.List;
import java.util.Optional;

import org.springframework.stereotype.Component;

/** The six destinations of Warper: Deep Time, ordered present -> deep past. */
@Component
public class EraCatalog {

    private static final List<EraContent> ERAS = List.of(
            new EraContent(
                    "present", "The Present", 0, "Holocene (Quaternary)",
                    "Home base. Today's continents, oceans and a 21% oxygen atmosphere: the reference point "
                            + "against which every other stop on the journey is compared.",
                    "high",
                    "Directly observed and measured today; no reconstruction required."),
            new EraContent(
                    "pangaea", "Coal Forests of Pangaea", 300, "Late Carboniferous (Pennsylvanian)",
                    "The continents are assembling into Pangaea. Equatorial swamp forests of giant lycopsid trees "
                            + "(Lepidodendron, Sigillaria), tree ferns and horsetails bury carbon that becomes today's coal. "
                            + "Giant arthropods such as the griffinfly Meganeura and the millipede-relative Arthropleura roam.",
                    "low",
                    "Plants are well known from coal-ball and compression fossils, but the high-oxygen atmosphere "
                            + "(often quoted as ~30-35%) is model-dependent, paleolongitude is unconstrained by "
                            + "paleomagnetism, and animal colours and behaviour are unknown."),
            new EraContent(
                    "triassic", "Dawn of the Dinosaurs", 230, "Late Triassic (Carnian)",
                    "About 20 million years after the end-Permian mass extinction, life has recovered in a hot, "
                            + "seasonal Pangaea. In the Ischigualasto valley of Argentina some of the earliest known "
                            + "dinosaurs, such as Eoraptor and Herrerasaurus, live alongside far more common rhynchosaurs "
                            + "and synapsids.",
                    "medium",
                    "Ischigualasto skeletons are superbly preserved and radiometrically dated (~231 Ma), but skin, "
                            + "feathers/scales and colour are not preserved and the exact family tree of the earliest "
                            + "dinosaurs is still debated."),
            new EraContent(
                    "jurassic", "Age of Giants", 150, "Late Jurassic (Kimmeridgian-Tithonian)",
                    "Pangaea is breaking apart and the young central Atlantic is widening. On the river floodplains "
                            + "of the Morrison Formation (western North America) sauropods such as Diplodocus, "
                            + "Apatosaurus, Brachiosaurus and Camarasaurus share the land with Allosaurus and Stegosaurus.",
                    "medium",
                    "Morrison skeletons are abundant, but skin colour, exact neck posture and soft tissues are "
                            + "inferred; continental latitudes come from paleomagnetism while longitudes are reconstructed "
                            + "from plate models."),
            new EraContent(
                    "eocene", "Walking Whales", 50, "Early Eocene (Ypresian)",
                    "The warmest sustained interval of the last 66 million years (Early Eocene Climatic Optimum): no "
                            + "permanent polar ice. On the shores of the Tethys Sea in what is now Pakistan, Pakicetus, "
                            + "a wolf-sized four-legged mammal, is one of the earliest known whales.",
                    "medium",
                    "Pakicetus is known from skulls and partial skeletons; its exact lifestyle (land animal that "
                            + "waded vs. semi-aquatic) is debated, and Eocene temperatures come from isotope and "
                            + "biomarker proxies with real uncertainty."),
            new EraContent(
                    "pliocene", "Lucy's World", 3, "Pliocene (Piacenzian)",
                    "At Hadar in Ethiopia's Afar region, Australopithecus afarensis walks upright through a mosaic of "
                            + "woodland, grassland and riverside forest. Lucy (AL 288-1, ~3.2 Ma) is the most famous "
                            + "individual of this small-brained, bipedal human relative.",
                    "high",
                    "Hundreds of A. afarensis fossils and well-dated volcanic layers constrain anatomy and age, but "
                            + "body hair, skin colour and behaviour are reconstructions, not direct observations."));

    public List<EraContent> all() {
        return ERAS;
    }

    public Optional<EraContent> find(String id) {
        return ERAS.stream().filter(e -> e.id().equals(id)).findFirst();
    }

    public boolean exists(String id) {
        return find(id).isPresent();
    }
}
