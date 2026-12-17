# Использованные источники

## Алгоритмы

1. Jacobson M.J., Huber K. The MAGENTA Block Cipher Algorithm.
   Deutsche Telekom AG, 1998. — Спецификация MAGENTA: функции f, PE, T,
   C, E^(3), F_y, Enc_K; раунды 6 (128/192 бит) и 8 (256 бит);
   палиндромное свойство Dec_K(M) = V(Enc_K(V(M))).
   Файл: docs/MAGENTA.pdf.

2. Rivest R.L., Robshaw M.J.B., Sidney R., Yin Y.L. The RC6 Block Cipher.
   Version 1.1, 1998. — Спецификация RC6: w=32, r=20 (AES-вариант),
   b=16/24/32 байта; key schedule S[0..2r+3], P32=0xB7E15163,
   Q32=0x9E3779B9; шифрование/расшифрование.
   Файл: docs/RC6.pdf.

3. Krovetz T. RC6 and RC5 Test Vectors For Multiple Block Sizes.
   IETF Internet-Draft draft-krovetz-rc6-rc5-vectors-00, 2018. —
   Тест-вектор RC6-32/20/16 (key 000102…0F, plaintext 000102…0F,
   ciphertext 3A96F9C7F6755CFE46F00E3DCD5D2A3C) для Rc6Tests.
   https://www.ietf.org/archive/id/draft-krovetz-rc6-rc5-vectors-00.txt

4. Roback E., Dworkin M. First Advanced Encryption Standard (AES)
   Candidate Conference. J. Res. NIST 104 (1999). — Отчёт AES1:
   MAGENTA и RC6 как кандидаты AES Round 1, их параметры (контекст).
   https://csrc.nist.rip/encryption/aes/round1/conf1/j41ce-rob.pdf
   (зеркало; оригинал — NIST).

5. NIST. AES Round 1 submission package для MAGENTA (файлы ecb_tbl.txt,
   ecb_vk.txt и др.). — Тест-векторы MAGENTA (9 векторов: 5 для 128-бит,
   2 для 192-бит, 2 для 256-бит), использованные в MagentaTests.
   (Указать конкретный архив/файл; общая страница
   csrc.nist.gov/projects/cryptographic-standards-and-guidelines —
   контекст, а не источник этих файлов.)

## Пароли

6. OWASP. Password Storage Cheat Sheet. — PBKDF2-HMAC-SHA256:
   600 000 итераций (recommended), соль, constant-time сравнение.
   https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html

7. Microsoft Learn. Rfc2898DeriveBytes.Pbkdf2. — API .NET для PBKDF2,
   используемый в PasswordHasher.
   https://learn.microsoft.com/dotnet/api/system.security.cryptography.rfc2898derivebytes.pbkdf2

## Стиль и платформа

8. Microsoft Learn. C# coding conventions. — Соглашения по стилю кода.
   https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/coding-conventions

9. Avalonia UI. Документация. — XAML, IStorageProvider (OpenFolderPickerAsync,
   SaveFilePickerAsync), Binding, ListBox, WrapPanel и т.д.
   https://docs.avaloniaui.net/

10. Npgsql. Документация. — NpgsqlDataSource, NpgsqlCommand, NpgsqlDataReader,
    NpgsqlDbType, PostgresException и т.д.
    https://www.npgsql.org/doc/
