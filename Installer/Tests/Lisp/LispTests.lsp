;; LispTests.lsp - the tests of the Lisp side of AggioAssistant
;; Copyright (C) 2026  Samuel Martineau
;;
;; This program is free software: you can redistribute it and/or modify
;; it under the terms of the GNU General Public License as published by
;; the Free Software Foundation, either version 3 of the License, or
;; (at your option) any later version.
;;
;; This program is distributed in the hope that it will be useful,
;; but WITHOUT ANY WARRANTY; without even the implied warranty of
;; MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
;; GNU General Public License for more details.
;;
;; You should have received a copy of the GNU General Public License
;; along with this program.  If not, see <https://www.gnu.org/licenses/>.
;;
;;-------------------------=={ End of Licence }==------------------------;;

;;  Loaded by the script of Run-AutoCADTests.ps1, after AggioAssistant.lsp, in accoreconsole
;;  (the Lisp side alone: Eval and Call) and in AutoCAD (the Lisp functions of the plug-in too,
;;  and the test extension that AgaTest-Run then calls). Before loading it, the script sets
;;  agt:out, the file of the results, one line a case: status|id|detail, status pass, fail or
;;  skip. The functions are found by their prefix, Aga: (Agl: before 2026-12-12), so that the
;;  same tests run on every branch. AGGIO_TEST_CLAUDE=1 also sends one request to Claude
;;  (Run), with the user's own Claude Code.

;; The symbol of the function, not its value: apply refuses the value of a function of
;; .NET (EXRXSUBR, "bad function"), but takes its symbol.
(defun agt:fn (name / s)
  (setq s (read (strcat agt:pre name)))
  (if (member (type (eval s)) '(SUBR USUBR EXRXSUBR)) s)
)

(defun agt:str (x) (if (= 'STR (type x)) x (vl-prin1-to-string x)))

(defun agt:clean (s / i)
  (setq s (agt:str s))
  (while (setq i (vl-string-search "\n" s)) (setq s (strcat (substr s 1 i) " " (substr s (+ i 2)))))
  (while (setq i (vl-string-search "|" s)) (setq s (strcat (substr s 1 i) "/" (substr s (+ i 2)))))
  (if (> (strlen s) 300) (strcat (substr s 1 300) "...") s)
)

(defun agt:result (status id detail)
  (write-line (strcat status "|" id "|" (agt:clean detail)) agt:file)
  (princ (strcat "\nAgaTest Lisp " status " " id))
)

;;  One case: f a function of no argument, its answer nil (pass), "skip: why", or a message (fail).
(defun agt:case (id f / r)
  (setq r (vl-catch-all-apply f nil))
  (cond
    ((vl-catch-all-error-p r) (agt:result "fail" id (strcat "Lisp error: " (vl-catch-all-error-message r))))
    ((null r) (agt:result "pass" id ""))
    ((and (= 'STR (type r)) (wcmatch r "skip:*")) (agt:result "skip" id (substr r 6)))
    ((and (= 'STR (type r)) (wcmatch r "pass:*")) (agt:result "pass" id (substr r 6)))
    (T (agt:result "fail" id r))
  )
)

(defun agt:get (k l) (cdr (assoc k l)))

;;  The function of the test extension: echoes the text it is given.
(defun AgaTest:Call (op a / input)
  (cond
    ((= op "Call")
     (setq input (cadr a))
     (list (cons "echo" (agt:get "text" input)))
    )
    ((= op "Card") (list (cons "title" "Test extension")))
    ((= op "Raise") (/ 1 0))
    (T nil)
  )
)
(vl-acad-defun 'AgaTest:Call)

(defun agt:run (/ ev call r)
  (setq agt:pre (if (eval (read "Aga:Eval")) "Aga:" "Agl:"))
  (setq ev (agt:fn "Eval") call (agt:fn "Call"))
  (if ev (setq ev (eval ev)))
  (if call (setq call (eval call)))

  ;; ---- the Lisp side (AggioAssistant.lsp) ----
  (agt:case "lsp.loaded" '(lambda () (if (and ev call) (strcat "pass:prefix " agt:pre) "AggioAssistant.lsp is not loaded: no Eval or Call.")))
  (if ev
    (progn
      (agt:case "lsp.eval.value" '(lambda (/ r) (setq r (ev "(+ 1 2)")) (if (/= (agt:get "value" r) "3") (agt:str r))))
      (agt:case "lsp.eval.several" '(lambda (/ r) (setq r (ev "(setq agt:x 2) (* agt:x 5)")) (if (/= (agt:get "value" r) "10") (agt:str r))))
      (agt:case "lsp.eval.string" '(lambda (/ r) (setq r (ev "\"bonjour\"")) (if (/= (agt:get "value" r) "\"bonjour\"") (agt:str r))))
      (agt:case "lsp.eval.unreadable" '(lambda (/ r) (setq r (ev "(+ 1")) (if (not (agt:get "error" r)) (agt:str r) (strcat "pass:" (agt:get "error" r)))))
      (agt:case "lsp.eval.error" '(lambda (/ r) (setq r (ev "(/ 1 0)")) (if (not (agt:get "error" r)) (agt:str r) (strcat "pass:" (agt:get "error" r)))))
      (agt:case "lsp.eval.notcode" '(lambda (/ r) (setq r (ev 12)) (if (not (agt:get "error" r)) (agt:str r))))
    )
  )
  (if call
    (progn
      (agt:case "lsp.call.answer" '(lambda (/ r) (setq r (call "AgaTest:Call" "Call" "(\"aggiotest_echo\" ((\"text\" . \"salut\")))")) (if (/= (agt:get "echo" r) "salut") (agt:str r))))
      (agt:case "lsp.call.undefined" '(lambda (/ r) (setq r (call "AgaTest:NoSuchFunction" "Call" "nil")) (if (not (agt:get "error" r)) (agt:str r))))
      (agt:case "lsp.call.unreadable" '(lambda (/ r) (setq r (call "AgaTest:Call" "Call" "((")) (if (not (agt:get "error" r)) (agt:str r))))
      (agt:case "lsp.call.raises" '(lambda (/ r) (setq r (call "AgaTest:Call" "Raise" "nil")) (if (not (agt:get "error" r)) (agt:str r))))
    )
  )

  ;; ---- the Lisp functions of the plug-in (AutoCAD only: the plug-in needs its window) ----
  (if (not (agt:fn "Info"))
    (agt:result "skip" "plugin.lisp" "The plug-in is not loaded here (accoreconsole, or it failed to load).")
    (progn
      (agt:case "plugin.info" '(lambda (/ r) (setq r (apply (agt:fn "Info") nil)) (if (agt:get "plugin" r) (strcat "pass:plugin " (agt:get "plugin" r) ", Claude Code " (if (= "" (agt:get "path" r)) "not found" (strcat (agt:str (agt:get "version" r)) ", signed in: " (agt:str (agt:get "loggedIn" r))))) (agt:str r))))
      (agt:case "plugin.aliases" '(lambda (/ miss)
          (foreach n '("Dyl:ClaudeRun" "Dyl:ClaudeInfo" "Dyl:AssistantShow" "AggioLabs:Info" "AggioLabs:Extension")
            (if (not (member (type (eval (read n))) '(SUBR EXRXSUBR USUBR))) (setq miss (cons n miss))))
          (if miss (strcat "Former names no longer defined: " (agt:str miss)))))
      (agt:case "plugin.selection" '(lambda () (vl-catch-all-apply (agt:fn "Selection") nil) nil))
      (agt:case "plugin.extension" '(lambda (/ r)
          (setq r (apply (agt:fn "Extension") (list "aggiotest" "AgaTest:Call"
                    (list (cons "tools" (list (list (cons "name" "aggiotest_echo")
                                                    (cons "description" "Echoes the text it is given (the test extension of AggioAssistant).")
                                                    (cons "schema" "{\"type\":\"object\",\"properties\":{\"text\":{\"type\":\"string\"}},\"required\":[\"text\"]}")
                                                    (cons "activity" "Echoing")))))
                    (list (cons "prompt" "The tool aggiotest_echo is for the tests only.")))))
          (if (not r) "(Extension ...) answered nil: see the command line.")))
      (if (= (getenv "AGGIO_TEST_CLAUDE") "1")
        (agt:case "plugin.run.claude" '(lambda (/ r)
            (setq r (apply (agt:fn "Run") (list "Answer with the single word OK, nothing else." nil "haiku" nil 120)))
            (if (car r) (strcat "pass:" (agt:str (cadr r))) (strcat "Claude did not answer: " (agt:str (cadr r))))))
        (agt:result "skip" "plugin.run.claude" "Not asked (-WithClaude sends one request to Claude with your Claude Code).")
      )
    )
  )
)

(if (not agt:out) (setq agt:out (strcat (getvar "TEMPPREFIX") "lisp-results.txt")))
(setq agt:file (open agt:out "w"))
(if agt:file
  (progn
    (vl-catch-all-apply 'agt:run nil)
    (write-line "end|end|" agt:file)
    (close agt:file)
    (setq agt:file nil)
  )
  (princ (strcat "\nAgaTest Lisp: cannot write " agt:out))
)
(princ)
