#include <stdio.h>
#include <stdlib.h>
#include <string.h>

int main(int argc, char *argv[]) {
    if (argc < 3) {
        how_write(argv[0]);
        return 1;
    }
    const char *flag = argv[1];
    const char *infile = argv[2];
    const char *outfile = NULL;
    char generated_out[1024];
    int has_n = 0;
    char cmd;
    if (flag[1] == 'n') {
        has_n = 1;
        cmd = flag[2];
    } else {
        has_n = 0;
        cmd = flag[1];
    }
    if (has_n) {
        if (argc != 4) {
            how_write(argv[0]);
            return 1;
        }
        outfile = argv[3];
    } else {
        if (argc != 3) {
            how_write(argv[0]);
            return 1;
        }
        snprintf(generated_out, sizeof(generated_out), "out_%s", infile);
        outfile = generated_out;
    }
    if (!outfile || outfile[0] == '\0') {
        fprintf(stderr, "Некорректное имя файла вывода\n");
        return 1;
    }
    FILE *out = fopen(outfile, "w");
    if (!out) {
        fprintf(stderr, "Ошибка открытия outfile: %s\n", outfile);
        return 1;
    }
    enum status st;
    if (cmd == 'd') {
        st = remove_digits(infile, out);
    } else if (cmd == 'i') {
        st = count_letters(infile, out);
    } else if (cmd == 's') {
        st = count_special(infile, out);
    } else if (cmd == 'a') {
        st = replace_non_digits_hex(infile, out);
    } else {
        how_write(argv[0]);
        fclose(out);
        return 1;
    }
    fclose(out);
    return 0;
}
