#include <jni.h>
#include <dlfcn.h>
#include <stdarg.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <limits.h>

typedef jint (*JNI_CreateJavaVM_t)(JavaVM **, JNIEnv **, void *);

static void set_error(char *buffer, size_t capacity, const char *format, ...) {
    if (buffer == NULL || capacity == 0) return;
    va_list args;
    va_start(args, format);
    vsnprintf(buffer, capacity, format, args);
    va_end(args);
}

static int invoke_main(JNIEnv *env, const char *main_class, char *error, size_t error_capacity) {
    jclass string_class = (*env)->FindClass(env, "java/lang/String");
    if (string_class == NULL || (*env)->ExceptionCheck(env)) {
        set_error(error, error_capacity, "Could not resolve java.lang.String");
        return -20;
    }

    jobjectArray arguments = (*env)->NewObjectArray(env, 0, string_class, NULL);
    if (arguments == NULL || (*env)->ExceptionCheck(env)) {
        set_error(error, error_capacity, "Could not allocate Java main arguments");
        return -21;
    }

    size_t length = strlen(main_class);
    char *class_name = (char *)malloc(length + 1);
    if (class_name == NULL) {
        set_error(error, error_capacity, "Out of memory preparing main class");
        return -22;
    }

    for (size_t i = 0; i <= length; i++) {
        class_name[i] = main_class[i] == '.' ? '/' : main_class[i];
    }

    jclass main_type = (*env)->FindClass(env, class_name);
    free(class_name);
    if (main_type == NULL || (*env)->ExceptionCheck(env)) {
        (*env)->ExceptionDescribe(env);
        (*env)->ExceptionClear(env);
        set_error(error, error_capacity, "Could not find Java main class");
        return -23;
    }

    jmethodID main_method = (*env)->GetStaticMethodID(
        env, main_type, "main", "([Ljava/lang/String;)V"
    );
    if (main_method == NULL || (*env)->ExceptionCheck(env)) {
        (*env)->ExceptionDescribe(env);
        (*env)->ExceptionClear(env);
        set_error(error, error_capacity, "Could not resolve main(String[])");
        return -24;
    }

    (*env)->CallStaticVoidMethod(env, main_type, main_method, arguments);
    if ((*env)->ExceptionCheck(env)) {
        (*env)->ExceptionDescribe(env);
        (*env)->ExceptionClear(env);
        set_error(error, error_capacity, "Java main method threw an exception");
        return -25;
    }

    return 0;
}

__attribute__((visibility("default")))
int necesse_jvm_run(
    const char *jvm_path,
    const char *java_home,
    const char *class_path,
    const char *main_class,
    const char *user_home,
    const char *temp_directory,
    const char *native_library_directory,
    const char *runtime_arch,
    const char *result_path,
    char *error,
    size_t error_capacity
) {
    if (jvm_path == NULL || java_home == NULL || class_path == NULL ||
        main_class == NULL || user_home == NULL || temp_directory == NULL ||
        native_library_directory == NULL || runtime_arch == NULL || result_path == NULL) {
        set_error(error, error_capacity, "A required JVM launch path is missing");
        return -1;
    }

    char library_path[PATH_MAX * 8];
    snprintf(
        library_path,
        sizeof(library_path),
        "%s/lib:%s/lib/%s:%s/lib/server:%s/lib/client:%s/lib/%s/server:%s/lib/jli:%s",
        java_home,
        java_home,
        runtime_arch,
        java_home,
        java_home,
        java_home,
        runtime_arch,
        java_home,
        native_library_directory
    );

    setenv("JAVA_HOME", java_home, 1);
    setenv("HOME", user_home, 1);
    setenv("TMPDIR", temp_directory, 1);
    setenv("LD_LIBRARY_PATH", library_path, 1);

    void *handle = dlopen(jvm_path, RTLD_NOW | RTLD_GLOBAL);
    if (handle == NULL) {
        set_error(error, error_capacity, "dlopen(libjvm.so) failed: %s", dlerror());
        return -2;
    }

    JNI_CreateJavaVM_t create_vm = (JNI_CreateJavaVM_t)dlsym(handle, "JNI_CreateJavaVM");
    if (create_vm == NULL) {
        set_error(error, error_capacity, "JNI_CreateJavaVM symbol was not found: %s", dlerror());
        dlclose(handle);
        return -3;
    }

    char java_home_option[PATH_MAX + 32];
    char class_path_option[PATH_MAX + 32];
    char library_path_option[PATH_MAX * 8 + 32];
    char user_home_option[PATH_MAX + 32];
    char temp_option[PATH_MAX + 32];
    char boot_library_option[PATH_MAX + 32];
    char result_option[PATH_MAX + 64];

    snprintf(java_home_option, sizeof(java_home_option), "-Djava.home=%s", java_home);
    snprintf(class_path_option, sizeof(class_path_option), "-Djava.class.path=%s", class_path);
    snprintf(library_path_option, sizeof(library_path_option), "-Djava.library.path=%s", library_path);
    snprintf(user_home_option, sizeof(user_home_option), "-Duser.home=%s", user_home);
    snprintf(temp_option, sizeof(temp_option), "-Djava.io.tmpdir=%s", temp_directory);
    snprintf(boot_library_option, sizeof(boot_library_option), "-Dsun.boot.library.path=%s/lib", java_home);
    snprintf(result_option, sizeof(result_option), "-Dnecesse.smoke.result=%s", result_path);

    JavaVMOption options[] = {
        { .optionString = java_home_option, .extraInfo = NULL },
        { .optionString = class_path_option, .extraInfo = NULL },
        { .optionString = library_path_option, .extraInfo = NULL },
        { .optionString = user_home_option, .extraInfo = NULL },
        { .optionString = temp_option, .extraInfo = NULL },
        { .optionString = boot_library_option, .extraInfo = NULL },
        { .optionString = result_option, .extraInfo = NULL },
        { .optionString = "-Djava.awt.headless=true", .extraInfo = NULL },
        { .optionString = "-Dfile.encoding=UTF-8", .extraInfo = NULL },
        { .optionString = "-Xms64m", .extraInfo = NULL },
        { .optionString = "-Xmx256m", .extraInfo = NULL }
    };

    JavaVMInitArgs init_args;
    init_args.version = JNI_VERSION_1_6;
    init_args.nOptions = (jint)(sizeof(options) / sizeof(options[0]));
    init_args.options = options;
    init_args.ignoreUnrecognized = JNI_TRUE;

    JavaVM *vm = NULL;
    JNIEnv *env = NULL;
    jint result = create_vm(&vm, &env, &init_args);
    if (result < 0 || vm == NULL || env == NULL) {
        set_error(error, error_capacity, "JNI_CreateJavaVM failed with code %d", result);
        dlclose(handle);
        return -4;
    }

    int main_result = invoke_main(env, main_class, error, error_capacity);
    (*vm)->DestroyJavaVM(vm);
    dlclose(handle);

    if (main_result != 0) return main_result;
    return 0;
}
