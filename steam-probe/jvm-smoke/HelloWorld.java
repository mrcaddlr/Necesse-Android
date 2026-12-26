import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;

public final class HelloWorld {
    private HelloWorld() {}

    public static void main(String[] args) throws Exception {
        String resultPath = System.getProperty("necesse.smoke.result");
        if (resultPath == null || resultPath.isBlank()) {
            throw new IllegalStateException("Smoke result path was not supplied");
        }

        String result = "NECESSE_JVM_SMOKE_OK:" + System.getProperty("java.version");
        Files.writeString(Path.of(resultPath), result, StandardCharsets.UTF_8);
    }
}
