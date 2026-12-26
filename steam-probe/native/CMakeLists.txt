cmake_minimum_required(VERSION 3.22.1)
project(necessejvm C)

add_library(necessejvm SHARED jvm_bridge.c)
target_compile_options(necessejvm PRIVATE -Wall -Wextra -Werror=return-type)
target_link_libraries(necessejvm PRIVATE dl log)
